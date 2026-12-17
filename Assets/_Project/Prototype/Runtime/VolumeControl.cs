using UnityEngine;
using UnityEngine.UIElements;

namespace Etazh.Prototype
{
    internal sealed class VolumeControl : VisualElement
    {
        private const string Preference = "Etazh.Volume";
        private readonly Label _label;
        private readonly SliderInt _slider;
        private readonly VisualElement _fill;

        public VolumeControl(string sliderName)
        {
            AddToClassList("volume-control");
            styleSheets.Add(Resources.Load<StyleSheet>("VolumeControl"));
            var row = new VisualElement();
            row.AddToClassList("volume-row");
            Add(row);
            var title = new Label("ГРОМКОСТЬ");
            title.AddToClassList("volume-label");
            MenuStyle.Pixel(title);
            row.Add(title);
            _label = new Label { pickingMode = PickingMode.Ignore };
            MenuStyle.Pixel(_label);
            _label.AddToClassList("volume-label");
            _label.AddToClassList("volume-value");
            row.Add(_label);
            _slider = new SliderInt(0, 100) { name = sliderName, tooltip = "Громкость игры" };
            Add(_slider);
            _fill = new VisualElement { pickingMode = PickingMode.Ignore };
            _fill.AddToClassList("volume-fill");
            _slider.Q(className: "unity-base-slider__tracker").Add(_fill);
            var save = _slider.schedule.Execute(PlayerPrefs.Save);
            save.Pause();
            _slider.RegisterValueChangedCallback(evt =>
            {
                Apply(evt.newValue);
                PlayerPrefs.SetInt(Preference, evt.newValue);
                Display(evt.newValue);
                save.ExecuteLater(250);
            });
            Refresh();
        }

        private static int Saved => Mathf.Clamp(PlayerPrefs.GetInt(Preference, 100), 0, 100);

        public static void Restore() => Apply(Saved);

        public void Refresh()
        {
            int percent = Saved;
            _slider.SetValueWithoutNotify(percent);
            Display(percent);
        }

        private void Display(int percent)
        {
            _label.text = $"{percent}%";
            _fill.style.width = Length.Percent(percent);
        }

        private static void Apply(int percent)
        {
            float gain = percent / 100f;
            AudioListener.volume = gain * gain;
        }
    }
}
