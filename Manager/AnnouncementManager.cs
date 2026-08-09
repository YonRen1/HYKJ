using System;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;
using Engine;
using Game;
using XmlUtilities;

namespace HYKJ
{
    /// <summary>
    /// 一条公告数据（对应远程 Announcement.json 的内容）
    /// </summary>
    public class AnnouncementInfo
    {
        /// <summary>公告唯一标识，用于判断公告是否有更新（若远程未提供则用内容指纹生成）</summary>
        public string Id;

        public string Title;

        /// <summary>公告正文，可包含换行符</summary>
        public string Content;

        /// <summary>公告发布时间（仅用于展示，可为空）</summary>
        public string Date;

        /// <summary>公告附带链接（可为空，为空时弹窗不显示链接按钮）</summary>
        public string Url;

        /// <summary>链接按钮文字（为空时使用默认文案）</summary>
        public string UrlText;

        public string DisplayTitle => string.IsNullOrEmpty(Title) ? "荒野科技公告" : Title;

        public override string ToString() => $"Id={Id}, Title={Title}, Date={Date}";
    }

    /// <summary>
    /// 公告管理器：
    /// 1. 游戏加载时后台拉取远程 Announcement.json 并解析；
    /// 2. 通过 ModLoader 的 LoadSettings/SaveSettings 钩子把公告缓存进本地 ModSettings.xml；
    /// 3. 首次加载或远程公告与本地缓存不一致时，在主界面自动弹窗；
    /// 4. 玩家主动点击公告按钮时，直接读取本地缓存弹窗。
    /// </summary>
    public static class AnnouncementManager
    {
        public const string fName = "AnnouncementManager";

        /// <summary>远程公告地址（仓库根目录 Announcement.json 的 raw 链接）</summary>
        public const string AnnouncementUrl = "https://gitee.com/YonRen/Survivalcraft2-HYKJ/raw/master/Announcement.json";

        /// <summary>本次会话最新从远程获取到的公告（未获取到则为 null）</summary>
        public static AnnouncementInfo Current { get; private set; }

        /// <summary>本地缓存（来自 ModSettings.xml，启动时由 LoadSettings 填入）</summary>
        public static AnnouncementInfo Local { get; private set; }

        /// <summary>是否正在获取中</summary>
        public static bool IsFetching { get; private set; }

        /// <summary>远程获取成功后是否已触发过写盘（防止每帧重复保存）</summary>
        static bool m_saveTriggered;

        /// <summary>本次会话是否已做过弹窗判定（进入主界面后置 true）</summary>
        static bool m_judged;

        /// <summary>本次会话进入主界面时的本地缓存快照（弹窗判定基准，避免被 Tick 先更新掉）</summary>
        static AnnouncementInfo m_sessionLocal;

        /// <summary>本次会话玩家已看过的公告（用于避免重复弹窗）</summary>
        static AnnouncementInfo m_lastShown;

        /// <summary>当前正在展示中的公告弹窗（防止自动弹窗与按钮弹窗叠窗；弹窗消失后由 Tick 清除）</summary>
        static Dialog m_showingDialog;

        // ==================== 获取与解析 ====================

        /// <summary>
        /// 游戏加载时调用：在后台线程开始拉取远程公告，不阻塞加载。
        /// </summary>
        public static void Initialize()
        {
            if (IsFetching || Current != null) return;
            IsFetching = true;
            Task.Run(async () =>
            {
                try
                {
                    Current = await FetchAsync();
                }
                catch (Exception e)
                {
                    Log.Warning($"[HYKJ] 公告获取失败，原因: {e.Message}");
                }
                finally
                {
                    IsFetching = false;
                }
            });
        }

        static async Task<AnnouncementInfo> FetchAsync()
        {
            using (JsonDocument document = await OnlineJsonReader.GetJsonFromUrlAsync(AnnouncementUrl))
            {
                AnnouncementInfo info = Parse(document.RootElement);
                if (info == null)
                {
                    throw new InvalidOperationException("公告JSON格式不正确");
                }
                Log.Information($"[HYKJ] 公告获取成功: {info}");
                return info;
            }
        }

        /// <summary>
        /// 解析远程 JSON 为公告数据。
        /// 支持的字段：Id、Title、Content、Date、Url、UrlText（均为字符串，大小写敏感）。
        /// Content 不能为空；Id 缺省时用 标题+日期+正文 生成稳定的指纹作为 Id。
        /// </summary>
        public static AnnouncementInfo Parse(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object) return null;
            string id = GetString(root, "Id");
            string title = GetString(root, "Title");
            string content = GetString(root, "Content");
            string date = GetString(root, "Date");
            string url = GetString(root, "Url");
            string urlText = GetString(root, "UrlText");
            if (string.IsNullOrEmpty(content)) return null; // 没有正文的公告没有意义
            if (string.IsNullOrEmpty(id))
            {
                // 允许不写 Id：根据内容生成稳定的指纹，内容一变 Id 就变，依然能触发"新公告"
                id = "hash-" + ComputeFingerprint(title + "|" + date + "|" + content);
            }
            return new AnnouncementInfo
            {
                Id = id,
                Title = title,
                Content = content,
                Date = date,
                Url = url,
                UrlText = urlText
            };
        }

        static string GetString(JsonElement root, string name)
        {
            if (root.TryGetProperty(name, out JsonElement element) && element.ValueKind == JsonValueKind.String)
            {
                return element.GetString() ?? string.Empty;
            }
            return string.Empty;
        }

        /// <summary>简单的非加密内容指纹（FNV-1a 64 位），避免引入额外依赖</summary>
        static string ComputeFingerprint(string text)
        {
            ulong hash = 14695981039346656037UL;
            foreach (char c in text)
            {
                hash ^= c;
                hash *= 1099511628211UL;
            }
            return hash.ToString("x16");
        }

        // ==================== 弹窗逻辑（须在 UI 线程调用） ====================

        /// <summary>
        /// 主界面每帧调用（ModLoader.AfterWidgetUpdate 中、且 widget 是 MainMenuScreen 时）。
        /// 判定基准是"进入主界面时的本地缓存快照"，而不是被本会话更新后的 Local，
        /// 这样即使公告在加载界面期间就已获取成功，进入主界面依然会正确弹窗。
        /// </summary>
        public static void TickMainMenu()
        {
            if (!m_judged)
            {
                m_judged = true;
                m_sessionLocal = Local; // 此时 LoadSettings 必然已执行完，Local 就是启动时的本地缓存
            }
            if (Current == null) return;
            if (IsSame(m_sessionLocal, Current)) return; // 与上次本地缓存一致 → 不弹
            if (m_lastShown != null && IsSame(m_lastShown, Current)) return; // 本次会话已看过 → 不弹
            if (DialogsManager.HasDialogs(null)) return; // 已有其它弹窗（如原版公告）时先不弹，避免叠窗
            m_lastShown = Current;
            ShowAnnouncement(Current);
        }

        /// <summary>
        /// 任意界面每帧调用：远程公告拿到后，把本地缓存更新为最新并写回 ModSettings.xml；
        /// 同时清理已被关闭的公告弹窗标记（防止被其它方式关闭后按钮/自动弹窗一直被挡住）。
        /// 必须等主界面完成过弹窗判定（m_judged）之后才允许更新 Local，
        /// 否则公告在加载界面期间就返回时，Local 会被提前更新导致漏弹窗。
        /// </summary>
        public static void Tick()
        {
            if (m_showingDialog != null && !DialogsManager.m_dialogs.Contains(m_showingDialog))
            {
                m_showingDialog = null; // 弹窗已被关闭（无论何种方式）
            }
            if (!m_judged) return;
            if (m_saveTriggered || Current == null) return;
            if (IsSame(Local, Current)) return;
            m_saveTriggered = true;
            Local = Current; // 更新内存中的本地缓存
            try
            {
                ModSettingsManager.SaveModSettings(); // 通过 SaveSettings 钩子写进 ModSettings.xml
                Log.Information($"[HYKJ] 公告已缓存到本地: {Local}");
            }
            catch (Exception e)
            {
                Log.Warning($"[HYKJ] 保存公告缓存失败，原因: {e.Message}");
            }
        }

        /// <summary>
        /// 玩家点击公告按钮时调用：直接读取本地缓存弹窗（不联网）。
        /// 没有缓存且远程也还没拿到时给出提示。
        /// </summary>
        public static void ShowFromCache()
        {
            if (m_showingDialog != null) return; // 已有公告弹窗在展示，避免叠窗
            if (Local != null)
            {
                m_lastShown = Local; // 玩家已主动查看，本次会话不再自动弹同样的公告
                ShowAnnouncement(Local);
                return;
            }
            if (Current != null)
            {
                m_lastShown = Current;
                ShowAnnouncement(Current);
                return;
            }
            MotdManager.CanShowBulletin = false;
            DialogsManager.ShowDialog(
                null,
                new MessageDialog(
                    LanguageControl.Get("ModGui", "2"),
                    LanguageControl.Get("ModGui", "3"),
                    LanguageControl.Ok,
                    null,
                    null
                )
            );
        }

        /// <summary>弹窗显示公告，并抑制游戏自带公告（避免两个弹窗叠在一起）</summary>
        public static void ShowAnnouncement(AnnouncementInfo info)
        {
            if (info == null) return;
            if (m_showingDialog != null) return; // 同一公告已在展示
            m_showingDialog = new AnnouncementDialog(info, delegate
            {
                // 关闭时同步原版公告时间，避免下次进主界面再弹原版公告
                try
                {
                    if (MotdManager.m_bulletin != null)
                    {
                        SettingsManager.BulletinTime = MotdManager.m_bulletin.Time;
                    }
                }
                catch (Exception e)
                {
                    Log.Warning($"[HYKJ] 同步公告时间失败: {e.Message}");
                }
            });
            MotdManager.CanShowBulletin = false;
            DialogsManager.ShowDialog(null, m_showingDialog);
        }

        /// <summary>两条公告是否相同（Id 与正文都一致才算相同）</summary>
        static bool IsSame(AnnouncementInfo a, AnnouncementInfo b)
        {
            if (a == null || b == null) return a == b;
            return string.Equals(a.Id, b.Id, StringComparison.Ordinal)
                && string.Equals(a.Content, b.Content, StringComparison.Ordinal);
        }

        // ==================== ModSettings.xml 持久化 ====================

        /// <summary>
        /// 启动时由 ModLoader.LoadSettings 调用，把本地缓存读入内存。
        /// xElement 是该模组的 &lt;Mod PackageName="..."&gt; 节点（可能没有子元素）。
        /// </summary>
        public static void LoadSettings(XElement xElement)
        {
            Local = null;
            try
            {
                XElement node = xElement?.Element("Announcement");
                if (node == null) return;
                Local = new AnnouncementInfo
                {
                    Id = XmlUtils.GetAttributeValue<string>(node, "Id", string.Empty),
                    Title = XmlUtils.GetAttributeValue<string>(node, "Title", string.Empty),
                    Date = XmlUtils.GetAttributeValue<string>(node, "Date", string.Empty),
                    Url = XmlUtils.GetAttributeValue<string>(node, "Url", string.Empty),
                    UrlText = XmlUtils.GetAttributeValue<string>(node, "UrlText", string.Empty),
                    Content = node.Element("Content")?.Value ?? string.Empty
                };
                Log.Information($"[HYKJ] 读取本地公告缓存: {Local}");
            }
            catch (Exception e)
            {
                Log.Warning($"[HYKJ] 读取本地公告缓存失败，原因: {e.Message}");
                Local = null;
            }
        }

        /// <summary>
        /// 保存时由 ModLoader.SaveSettings 调用，把当前公告写入 ModSettings.xml 对应节点。
        /// </summary>
        public static void SaveSettings(XElement xElement)
        {
            AnnouncementInfo info = Local ?? Current;
            if (info == null) return;
            XElement node = new("Announcement");
            XmlUtils.SetAttributeValue(node, "Id", info.Id);
            XmlUtils.SetAttributeValue(node, "Title", info.Title);
            XmlUtils.SetAttributeValue(node, "Date", info.Date);
            XmlUtils.SetAttributeValue(node, "Url", info.Url);
            XmlUtils.SetAttributeValue(node, "UrlText", info.UrlText);
            node.Add(new XElement("Content", info.Content ?? string.Empty));
            xElement.Add(node);
        }
    }
}
