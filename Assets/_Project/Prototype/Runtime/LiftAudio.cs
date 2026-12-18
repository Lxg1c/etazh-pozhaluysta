using UnityEngine;
using UnityEngine.UIElements;

namespace Etazh.Prototype
{
    internal sealed class LiftAudio
    {
        private readonly AudioSource _motor;
        private readonly AudioSource _effects;
        private readonly AudioClip _select = Resources.Load<AudioClip>("Sounds/Select");
        private readonly AudioClip _arrival = Resources.Load<AudioClip>("Sounds/Arrival");
        private readonly AudioClip _doors = Resources.Load<AudioClip>("Sounds/Doors");
        private readonly AudioClip _buy = Resources.Load<AudioClip>("Sounds/Buy");
        private readonly AudioClip _complete = Resources.Load<AudioClip>("Sounds/Complete");
        private readonly VisualElement _root;
        private int _lastClickFrame = -1;
        private bool _moving;

        public LiftAudio(GameObject owner, VisualElement root)
        {
            _effects = owner.AddComponent<AudioSource>();
            _effects.playOnAwake = false;
            _motor = owner.AddComponent<AudioSource>();
            _motor.playOnAwake = false;
            _motor.loop = true;
            _motor.clip = Resources.Load<AudioClip>("Sounds/Motor");
            _motor.volume = 0.56f;
            _root = root;
            root.RegisterCallback<ClickEvent>(MenuClick, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(MenuClick, TrickleDown.TrickleDown);
        }

        private void MenuClick(EventBase evt)
        {
            if (evt.target is Button button && button.enabledInHierarchy && button.ClassListContains("menu-key"))
                Select();
        }

        public void Select()
        {
            if (_lastClickFrame == Time.frameCount)
                return;
            _lastClickFrame = Time.frameCount;
            _effects.PlayOneShot(_select, 0.85f);
        }

        public void Purchase() => _effects.PlayOneShot(_buy);

        public void UpdateLift(ShiftModel shift, bool paused)
        {
            bool moving = !paused && !shift.Finished && shift.State == LiftState.Moving;
            if (_moving == moving)
                return;
            _moving = moving;
            if (moving)
            {
                _motor.pitch = (float)ShiftRules.TravelTicksPerFloor / shift.TravelTicks;
                _motor.Play();
            }
            else
                _motor.Stop();
        }

        public void OnTick(ShiftModel shift)
        {
            if (shift.Finished)
                _effects.PlayOneShot(_complete);
            else if (shift.State == LiftState.DoorsOpen && shift.DoorsOpenedAt == shift.Tick)
            {
                if (_moving)
                    _effects.PlayOneShot(_arrival, 0.8f);
                _effects.PlayOneShot(_doors);
            }
            UpdateLift(shift, false);
        }

        public void Stop()
        {
            _moving = false;
            _motor.Stop();
            _effects.Stop();
        }

        public void Detach()
        {
            _root.UnregisterCallback<ClickEvent>(MenuClick, TrickleDown.TrickleDown);
            _root.UnregisterCallback<NavigationSubmitEvent>(MenuClick, TrickleDown.TrickleDown);
        }
    }
}
