using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Etazh.Prototype
{
    internal static class MenuStyle
    {
        public static void Apply(VisualElement root)
        {
            root.styleSheets.Add(Resources.Load<StyleSheet>("MenuStyle"));
            root.AddToClassList("menu-theme");
        }

        public static void Frame(VisualElement panel)
        {
            panel.AddToClassList("menu-frame");
            foreach (string corner in new[] { "tl", "tr", "bl", "br" })
            {
                var bolt = new VisualElement { pickingMode = PickingMode.Ignore };
                bolt.AddToClassList("frame-bolt");
                bolt.AddToClassList(corner);
                panel.Add(bolt);
            }
        }

        public static Label Heading(VisualElement parent, string title)
        {
            var label = new Label(title) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("menu-heading");
            Pixel(label);
            parent.Add(label);
            return label;
        }

        public static void Banner(VisualElement parent, string text, bool window = false)
        {
            var banner = new VisualElement { pickingMode = PickingMode.Ignore };
            banner.AddToClassList("lobby-banner");
            var lobby = new VisualElement { pickingMode = PickingMode.Ignore };
            lobby.AddToClassList("lobby-crop");
            lobby.style.backgroundImage = Resources.Load<Texture2D>("Menu/Lobby");
            lobby.EnableInClassList("rain-window", window);
            banner.Add(lobby);
            parent.Add(banner);
            Heading(banner, text);
        }

        public static Button Key(VisualElement parent, string name, string text, Action action,
            bool primary = false, bool compact = false)
        {
            var key = new Button(action) { name = name, text = text };
            key.AddToClassList("menu-key");
            key.EnableInClassList("primary", primary);
            if (!compact)
                Pixel(key);
            parent.Add(key);
            return key;
        }

        public static void Pixel(VisualElement element)
        {
            element.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("Fonts/PressStart2P-Regular"));
        }
    }
}
