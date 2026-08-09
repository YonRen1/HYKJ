using System;
using System.Xml.Linq;
using Engine;
using Game;

namespace HYKJ
{
    /// <summary>
    /// 公告弹窗（由原 GXDialog 重写而来）。
    /// 展示标题、发布时间、可滚动正文，可选的链接按钮（点击调用系统浏览器打开）。
    /// </summary>
    public class AnnouncementDialog : Dialog
    {
        public AnnouncementDialog(AnnouncementInfo info, Action onClose)
        {
            XElement xelement = ContentManager.Get<XElement>("HYKJDialogs/AnnouncementDialog", null);
            base.LoadContents(this, xelement);

            m_titleLabel = Children.Find<LabelWidget>("TitleLabel", true);
            m_dateLabel = Children.Find<LabelWidget>("DateLabel", true);
            m_contentLabel = Children.Find<LabelWidget>("ContentLabel", true);
            m_okButton = Children.Find<ButtonWidget>("OkButton", true);
            m_linkButton = Children.Find<ButtonWidget>("LinkButton", false);

            m_titleLabel.Text = info.DisplayTitle;

            m_dateLabel.Text = string.IsNullOrEmpty(info.Date) ? string.Empty : "发布时间：" + info.Date;
            m_dateLabel.IsVisible = !string.IsNullOrEmpty(info.Date);

            m_contentLabel.Text = info.Content ?? string.Empty;
            m_okButton.IsVisible = true;

            if (m_linkButton != null && !string.IsNullOrEmpty(info.Url))
            {
                m_linkButton.IsVisible = true;
                m_linkButton.Text = string.IsNullOrEmpty(info.UrlText)
                    ? LanguageControl.Get("ModGui", "14")
                    : info.UrlText;
            }

            m_url = info.Url;
            OnClose = onClose;
        }

        public override void Update()
        {
            if (m_okButton.IsClicked)
            {
                DialogsManager.HideDialog(this);
                OnClose?.Invoke();
                OnClose = null; // 防止重复回调
                return;
            }
            if (m_linkButton != null && m_linkButton.IsVisible && m_linkButton.IsClicked && !string.IsNullOrEmpty(m_url))
            {
                WebBrowserManager.LaunchBrowser(m_url);
            }
        }

        LabelWidget m_titleLabel;
        LabelWidget m_dateLabel;
        LabelWidget m_contentLabel;
        ButtonWidget m_okButton;
        ButtonWidget m_linkButton;
        string m_url;
        Action OnClose;
    }
}
