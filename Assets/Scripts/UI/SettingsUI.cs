using NutCrown.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NutCrown.UI
{
    /// <summary>Music, sound, vibration, language, privacy policy, terms and version.</summary>
    public sealed class SettingsUI : UIScreen
    {
        private TextMeshProUGUI _title;
        private UISwitch _music;
        private UISwitch _sound;
        private UISwitch _vibration;
        private TextMeshProUGUI _languageLabel;
        private TextMeshProUGUI _languageValue;
        private UIButton _privacy;
        private UIButton _terms;
        private TextMeshProUGUI _version;

        public override bool IsPopup => true;

        protected override void Build()
        {
            Image dim = UIFactory.Image(Root, "Dim", null, UITheme.Dim);
            UIFactory.Stretch(dim.rectTransform, -200f, -200f, -200f, -200f);
            dim.raycastTarget = true;

            RectTransform panel = UIFactory.Panel(Root, new Vector2(900f, 1360f), UITheme.PanelTop, UITheme.PanelBottom);
            UIFactory.Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 1360f));
            PopTarget = panel;

            _title = UIFactory.Heading(panel, "Settings", UITheme.FontTitle, UITheme.Heading);
            UIFactory.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(700f, 110f));

            UIButton close = UIFactory.RoundButton(panel, "close", UITheme.Red, 110f, () => UI.ClosePopup(this));
            UIFactory.Place(close.Rect, new Vector2(1f, 1f), new Vector2(10f, 10f), new Vector2(110f, 110f), new Vector2(0.5f, 0.5f));

            float y = -260f;
            _music = UIFactory.Switch(panel, "music", "Music", true, v => Game.SetMusic(v));
            UIFactory.Place((RectTransform)_music.transform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(760f, 120f));
            _sound = UIFactory.Switch(panel, "sound", "Sound", true, v => Game.SetSound(v));
            UIFactory.Place((RectTransform)_sound.transform, new Vector2(0.5f, 1f), new Vector2(0f, y - 150f), new Vector2(760f, 120f));
            _vibration = UIFactory.Switch(panel, "vibration", "Vibration", true, v => Game.SetVibration(v));
            UIFactory.Place((RectTransform)_vibration.transform, new Vector2(0.5f, 1f), new Vector2(0f, y - 300f), new Vector2(760f, 120f));

            // Language row
            RectTransform langRow = UIFactory.Rect("Language", panel);
            UIFactory.Place(langRow, new Vector2(0.5f, 1f), new Vector2(0f, y - 450f), new Vector2(760f, 120f));
            Image globe = UIFactory.Image(langRow, "Icon", TextureFactory.Icon("globe"), Color.white);
            UIFactory.Place(globe.rectTransform, new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(76f, 76f));
            _languageLabel = UIFactory.Text(langRow, "Language", UITheme.FontBody, Color.white, TextAlignmentOptions.Left);
            UIFactory.Place(_languageLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(110f, 0f), new Vector2(300f, 90f), new Vector2(0f, 0.5f));
            UIButton prev = UIFactory.RoundButton(langRow, "left", UITheme.Blue, 84f, () => ChangeLanguage(-1));
            UIFactory.Place(prev.Rect, new Vector2(1f, 0.5f), new Vector2(-330f, 0f), new Vector2(84f, 84f));
            _languageValue = UIFactory.Text(langRow, "English", UITheme.FontSmall, Color.white);
            UIFactory.Place(_languageValue.rectTransform, new Vector2(1f, 0.5f), new Vector2(-180f, 0f), new Vector2(220f, 80f));
            UIButton next = UIFactory.RoundButton(langRow, "right", UITheme.Blue, 84f, () => ChangeLanguage(1));
            UIFactory.Place(next.Rect, new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(84f, 84f));

            _privacy = UIFactory.Button(panel, "Privacy Policy", UITheme.Blue, new Vector2(640f, 130f), () => Game.OpenPrivacy(), "doc", UITheme.FontBody);
            UIFactory.Place(_privacy.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 400f), new Vector2(640f, 130f));
            _terms = UIFactory.Button(panel, "Terms & Conditions", UITheme.Blue, new Vector2(640f, 130f), () => Game.OpenTerms(), "doc", UITheme.FontBody);
            UIFactory.Place(_terms.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(640f, 130f));

            _version = UIFactory.Text(panel, "", 28f, UITheme.TextSoft);
            UIFactory.Place(_version.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(700f, 50f));
        }

        private void ChangeLanguage(int dir)
        {
            Game.SetLanguage(Game.Loc.Cycle(dir));
        }

        protected override void OnShow()
        {
            var s = Game.Data.Settings;
            _music.Set(s.MusicOn, false);
            _sound.Set(s.SoundOn, false);
            _vibration.Set(s.VibrationOn, false);
            Relocalize();
        }

        public override void Relocalize()
        {
            if (Game == null) return;
            var loc = Game.Loc;
            _title.text = loc.Get("settings");
            _music.Label.text = loc.Get("music");
            _sound.Label.text = loc.Get("sound");
            _vibration.Label.text = loc.Get("vibration");
            _languageLabel.text = loc.Get("language");
            _languageValue.text = loc.DisplayName;
            _privacy.SetText(loc.Get("privacy"));
            _terms.SetText(loc.Get("terms"));
            _version.text = $"{loc.Get("version")} {Application.version}  •  Ads: {Game.Ads.ProviderName}";
        }
    }
}
