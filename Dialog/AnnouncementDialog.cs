using System;
using System.Xml.Linq;
using Engine;
using Game;

namespace HYKJ
{
    /// <summary>
    /// 公告弹窗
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

            m_titleLabel.Text = info.DisplayTitle;

            m_dateLabel.Text = string.IsNullOrEmpty(info.Date) ? string.Empty : LanguageControl.Get("ModGui", "14") + info.Date;
            m_dateLabel.IsVisible = !string.IsNullOrEmpty(info.Date);

            m_contentLabel.Text = info.Content ?? string.Empty;
            m_okButton.IsVisible = true;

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
        }

        LabelWidget m_titleLabel;
        LabelWidget m_dateLabel;
        LabelWidget m_contentLabel;
        ButtonWidget m_okButton;
        ButtonWidget m_linkButton;
        Action OnClose;
    }
}
