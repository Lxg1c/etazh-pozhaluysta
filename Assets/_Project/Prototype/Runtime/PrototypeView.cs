using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Etazh.Prototype
{
    internal sealed class PrototypeView
    {
        private const string RouteHint = "Конечный этаж задаёт маршрут. По пути можно забрать попутчиков.";

        private readonly bool _artMode;
        private readonly Func<PassengerCall, Sprite> _portrait;
        private readonly Font _displayFont;
        private readonly Label _clock;
        private readonly Label _phase;
        private readonly Label _score;
        private readonly Label _record;
        private readonly VisualElement _recordPanel;
        private readonly VisualElement _taskPanel;
        private readonly Label _taskName;
        private readonly Label _day;
        private readonly Label _patienceBonus;
        private readonly Label _objective;
        private readonly VisualElement _goalFill;
        private int _previousProgress = -1;
        private readonly Label _satisfaction;
        private readonly VisualElement _satisfactionMeter;
        private readonly VisualElement _satisfactionPointer;
        private readonly Texture2D[] _satisfactionFaces;
        private readonly IVisualElementScheduledItem _settleSatisfactionFace;
        private int _lastSatisfaction = -1;
        private readonly Label _status;
        private readonly Label _cabinContents;
        private readonly Label _cabinRoutes;
        private readonly Label _weight;
        private readonly Label _space;
        private readonly VisualElement _weightFill;
        private readonly VisualElement _spaceFill;
        private readonly VisualElement _weightReserve;
        private readonly VisualElement _spaceReserve;
        private readonly VisualElement[] _approaching = new VisualElement[ShiftRules.FloorCount];
        private readonly VisualElement[] _waitingPeople = new VisualElement[ShiftRules.FloorCount];
        private readonly Label[] _transfers = new Label[ShiftRules.FloorCount];
        private readonly VisualElement _shiftProgress;
        private readonly VisualElement _cabin;
        private readonly VisualElement _artLiftMarker;
        private readonly Label _artLiftDirection;
        private readonly VisualElement _artLandingLight;
        private readonly VisualElement _overlay;
        private readonly Label _overlayTitle;
        private readonly Label _overlayBody;
        private readonly VisualElement _results;
        private readonly Label _points;
        private readonly Label _bestScore;
        private readonly Button _start;
        private readonly Button _pause;
        private readonly Button _resume;
        private readonly VisualElement _pauseOverlay;
        private readonly VisualElement _pauseActions;
        private readonly VisualElement _returnConfirmation;
        private readonly Button _cancelReturn;
        private readonly Button _requestReturn;
        private readonly VolumeControl _pauseVolume;
        private readonly Label[] _queue = new Label[ShiftRules.FloorCount];
        private readonly Label[] _stairs = new Label[ShiftRules.FloorCount];
        private readonly Label[] _eventNotices = new Label[ShiftRules.FloorCount];
        private readonly Button[] _buttons = new Button[ShiftRules.FloorCount];
        private readonly Label[] _floorStates = new Label[ShiftRules.FloorCount];
        private readonly VisualElement[] _riderPortraits = new VisualElement[ShiftRules.FloorCount];

        private sealed class WaitingCard : VisualElement
        {
            internal readonly Label Load;
            internal readonly Label Reward;
            internal readonly VisualElement Patience;

            internal WaitingCard(bool showPatience)
            {
                AddToClassList("passenger-card");
                VisualElement details = AddBox(this, "passenger-details");
                Load = AddLabel(details, "", "passenger-load");
                Reward = AddLabel(details, "", "passenger-reward");
                if (showPatience)
                    Patience = AddBox(AddBox(this, "patience-track"), "patience-fill");
            }
        }

        public PrototypeView(VisualElement root, Action<int> selectFloor, Action start,
            RenderTexture artwork = null, Func<PassengerCall, Sprite> portrait = null, bool scenePreview = false,
            Action returnToMenu = null, Action togglePause = null)
        {
            _artMode = artwork != null || scenePreview;
            _portrait = portrait;
            root.styleSheets.Add(Resources.Load<StyleSheet>("ElevatorPrototype"));
            MenuStyle.Apply(root);
            root.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("Fonts/LiberationSans"));
            root.AddToClassList("screen");
            if (_artMode)
            {
                root.AddToClassList("art-screen");
                _displayFont = Resources.Load<Font>("Fonts/PressStart2P-Regular");
            }
            VisualElement header = AddBox(root, "header");
            VisualElement counters = header;
            if (_artMode)
            {
                counters = AddBox(header, "art-counters");

            }
            else
            {
                VisualElement title = AddBox(header, "heading");
                AddLabel(title, "Этаж, пожалуйста", "title");
                _phase = AddLabel(title, "", "phase");
            }

            VisualElement clock = AddBox(counters, "clock");
            if (!_artMode)
                AddLabel(clock, "ДО КОНЦА СМЕНЫ", "eyebrow");
            else
                _day = AddLabel(clock, "", "muted");
            _clock = AddLabel(clock, "", "clock-value");
            _clock.name = "clock";
            VisualElement shiftTrack = AddBox(clock, "shift-track");
            _shiftProgress = AddBox(shiftTrack, "shift-progress");

            VisualElement score = AddBox(counters, "score");
            AddLabel(score, "СЧЁТ", "muted");
            _score = AddLabel(score, "0", "score-value");
            _score.name = "score";
            if (_artMode)
            {
                _recordPanel = AddBox(counters, "art-record");
                AddLabel(_recordPanel, "РЕКОРД", "muted");
                _record = AddLabel(_recordPanel, "0", "score-value");
                _record.name = "record";
                ApplyDisplayFont(counters);

                _taskPanel = AddBox(header, "task-panel");
                _taskPanel.style.display = DisplayStyle.None;
                var taskRow = AddBox(_taskPanel, "task-row");
                _taskName = AddLabel(taskRow, "", "task-name");
                _objective = AddLabel(taskRow, "", "shift-task");
                _objective.name = "shift-task";
                ApplyDisplayFont(_objective);
                _goalFill = AddBox(AddBox(_taskPanel, "task-track"), "task-fill");
            }

            _satisfactionMeter = AddBox(header, "satisfaction");
            if (_artMode)
            {
                _satisfactionMeter.tooltip = "Довольство пассажиров";
                var moodRow = AddBox(_satisfactionMeter, "mood-row");
                var satisfactionTrack = AddBox(moodRow, "satisfaction-track");
                satisfactionTrack.name = "satisfaction-track";
                satisfactionTrack.style.backgroundImage = Resources.Load<Texture2D>("Hud/mood-gradient");
                _satisfactionPointer = AddBox(satisfactionTrack, "satisfaction-pointer");
                _satisfactionPointer.pickingMode = PickingMode.Ignore;
                _satisfactionFaces = new[]
                {
                    Resources.Load<Texture2D>("Hud/mood-unhappy"),
                    Resources.Load<Texture2D>("Hud/mood-neutral"),
                    Resources.Load<Texture2D>("Hud/mood-happy")
                };
                _settleSatisfactionFace = _satisfactionPointer.schedule.Execute(() =>
                    _satisfactionPointer.style.scale = new Scale(Vector3.one));
                _settleSatisfactionFace.Pause();
                _satisfaction = AddLabel(moodRow, "", "satisfaction-value");
                _patienceBonus = AddLabel(_satisfactionMeter, "", "patience-bonus");
                _patienceBonus.name = "patience-bonus";
                ApplyDisplayFont(_satisfaction);
            }
            else
            {
                VisualElement heading = AddBox(_satisfactionMeter, "satisfaction-heading");
                AddLabel(heading, "ДОВОЛЬСТВО", "eyebrow");
                _satisfaction = AddLabel(heading, "", "satisfaction-value");
                VisualElement satisfactionTrack = AddBox(_satisfactionMeter, "satisfaction-track");
                AddBox(satisfactionTrack, "satisfaction-midpoint");
                _satisfactionPointer = AddBox(satisfactionTrack, "satisfaction-pointer");
            }
            _satisfaction.name = "satisfaction";
            _satisfactionPointer.name = "satisfaction-pointer";

            VisualElement stage = AddBox(root, "stage");
            VisualElement controls;
            if (_artMode)
            {
                var capacity = AddBox(header, "art-capacity");
                (_weight, _weightFill, _weightReserve) = CreateMeter(AddBox(capacity, "art-weight"), "capacity-weight");
                (_space, _spaceFill, _spaceReserve) = CreateMeter(AddBox(capacity, "art-space"), "capacity-space");
                ApplyDisplayFont(_weight);
                ApplyDisplayFont(_space);
                header.Add(_satisfactionMeter);
                var board = CreateArtBoard(stage, artwork, header);
                controls = board.Rail;
                _artLiftMarker = AddBox(board.Shaft, "art-lift-marker");
                _artLiftMarker.name = "art-lift-marker";
                _artLiftMarker.pickingMode = PickingMode.Ignore;
                _artLiftMarker.style.backgroundImage = Resources.Load<Texture2D>("Hud/position-cabin");
                _artLiftDirection = AddLabel(_artLiftMarker, "", "art-lift-direction");
                _artLiftDirection.name = "art-lift-direction";
                _artLiftDirection.pickingMode = PickingMode.Ignore;
                _artLandingLight = AddBox(board.Shaft, "art-landing-light");
                _artLandingLight.name = "art-landing-light";
                _artLandingLight.pickingMode = PickingMode.Ignore;
                PositionCabin(1);
            }
            else
            {
                VisualElement building = AddBox(stage, "building");
                VisualElement buildingTitle = AddBox(building, "building-title");
                AddLabel(buildingTitle, "ПЛОЩАДКИ", "eyebrow");
                AddLabel(buildingTitle, "ЛИФТ", "eyebrow");
                VisualElement floors = AddBox(building, "floors");
                for (int floor = ShiftRules.FloorCount; floor >= 1; floor--)
                    CreateFloor(floors, floor);

                _cabin = AddBox(floors, "cabin");
                controls = AddBox(stage, "controls");
                var capacity = AddBox(controls, "capacity");
                (_weight, _weightFill, _weightReserve) = CreateMeter(capacity, "capacity-weight");
                (_space, _spaceFill, _spaceReserve) = CreateMeter(capacity, "capacity-space");
            }
            if (!_artMode)
            {
                _cabin.pickingMode = PickingMode.Ignore;
                _cabinContents = AddLabel(_cabin, "", "cabin-contents");
                _cabinRoutes = AddLabel(_cabin, "", "cabin-routes");
                _cabinRoutes.name = "cabin-routes";
            }
            if (!_artMode)
                AddLabel(controls, "ОСТАНОВКИ", "eyebrow");
            for (int floor = ShiftRules.FloorCount; floor >= 1; floor--)
            {
                CreateControl(controls, floor, selectFloor);
                if (_artMode)
                    CreateArtFloorInfo(_buttons[floor - 1], floor);
            }

            if (!_artMode)
            {
                _status = AddLabel(controls, "", "status");
                _status.name = "lift-status";
            }
            _pause = new Button(togglePause) { name = "pause-shift", tooltip = "Пауза · Esc" };
            _pause.AddToClassList("pause-button");
            _pause.SetEnabled(false);
            header.Add(_pause);
            for (int i = 0; i < 2; i++)
                AddBox(_pause, "pause-bar").pickingMode = PickingMode.Ignore;

            _overlay = AddBox(root, "overlay");
            VisualElement card = AddBox(_overlay, "card");
            MenuStyle.Frame(card);
            _overlayTitle = MenuStyle.Heading(card, "");
            _results = AddBox(card, "result-scores");
            _points = ResultColumn(_results, "СЧЁТ");
            _bestScore = ResultColumn(_results, "РЕКОРД");
            _overlayBody = AddLabel(card, "", "card-body");
            _start = MenuStyle.Key(card, "start-shift", "", start, true);
            if (returnToMenu != null)
                MenuStyle.Key(card, "return-to-menu", "Главное меню", returnToMenu);

            _pauseOverlay = AddBox(root, "overlay");
            _pauseOverlay.name = "shift-pause";
            _pauseOverlay.style.display = DisplayStyle.None;
            VisualElement pauseCard = AddBox(_pauseOverlay, "pause-card");
            MenuStyle.Frame(pauseCard);
            _pauseActions = new VisualElement();
            pauseCard.Add(_pauseActions);
            MenuStyle.Banner(_pauseActions, "ПАУЗА");
            _pauseVolume = new VolumeControl("pause-volume");
            _pauseActions.Add(_pauseVolume);
            _resume = MenuStyle.Key(_pauseActions, "resume-shift", "Продолжить", togglePause, true);
            if (returnToMenu != null)
            {
                _requestReturn = MenuStyle.Key(_pauseActions, "pause-return-to-menu", "Главное меню",
                    () => SetReturnConfirmation(true));
                _returnConfirmation = new VisualElement { name = "confirm-return-panel" };
                _returnConfirmation.style.display = DisplayStyle.None;
                pauseCard.Add(_returnConfirmation);
                MenuStyle.Heading(_returnConfirmation, "Прервать смену?");
                AddLabel(_returnConfirmation, "Результат этой смены не сохранится.", "card-body");
                _cancelReturn = MenuStyle.Key(_returnConfirmation, "cancel-return-to-menu", "Остаться",
                    () => SetReturnConfirmation(false), true);
                MenuStyle.Key(_returnConfirmation, "confirm-return-to-menu", "Выйти в меню", returnToMenu)
                    .AddToClassList("leave-shift");
            }
        }

        private static Label ResultColumn(VisualElement parent, string title)
        {
            var column = AddBox(parent, "result-column");
            MenuStyle.Pixel(AddLabel(column, title, "result-caption"));
            var value = AddLabel(column, "", "result-value");
            MenuStyle.Pixel(value);
            return value;
        }

        public void PrepareShift(ShiftModel shift)
        {
            _previousProgress = -1;
            if (!_artMode)
                return;

            bool career = shift.Day != 0;
            _recordPanel.style.display = career ? DisplayStyle.None : DisplayStyle.Flex;
            _taskPanel.style.display = career ? DisplayStyle.Flex : DisplayStyle.None;
            _day.text = career ? $"ДЕНЬ {shift.Day}" : "ВРЕМЯ";
        }

        public void SetPaused(bool paused)
        {
            _pauseOverlay.style.display = paused ? DisplayStyle.Flex : DisplayStyle.None;
            _pause.SetEnabled(!paused);
            if (paused)
            {
                if (_returnConfirmation != null)
                {
                    _returnConfirmation.style.display = DisplayStyle.None;
                    _pauseActions.style.display = DisplayStyle.Flex;
                }
                foreach (Button button in _buttons)
                    button.SetEnabled(false);
                _pauseVolume.Refresh();
            }
            Button focus = paused ? _resume : _pause;
            focus.schedule.Execute(() => focus.Focus());
        }

        public bool CancelReturnToMenu()
        {
            if (_returnConfirmation == null || _returnConfirmation.style.display != DisplayStyle.Flex)
                return false;

            SetReturnConfirmation(false);
            return true;
        }

        private void SetReturnConfirmation(bool visible)
        {
            _returnConfirmation.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            _pauseActions.style.display = visible ? DisplayStyle.None : DisplayStyle.Flex;
            Button focus = visible ? _cancelReturn : _requestReturn;
            focus.schedule.Execute(() => focus.Focus());
        }

        public void ShowIntro()
        {
            _results.style.display = DisplayStyle.None;
            _overlayTitle.text = "Первая смена";
            _overlayBody.text = RouteHint + "\nЗа пять минут нужно развезти как можно больше людей.";
            _start.text = "Начать смену";
            _overlay.style.display = DisplayStyle.Flex;
            _start.schedule.Execute(() => _start.Focus());
        }

        public void HideOverlay() => _overlay.style.display = DisplayStyle.None;

        public void ShowResults(ShiftModel model, int best)
        {
            _overlayTitle.text = "Смена окончена";
            _results.style.display = DisplayStyle.Flex;
            _points.text = model.Score.ToString();
            _bestScore.text = best.ToString();
            _overlayBody.text = $"Доставлено {model.Delivered}   ·   По лестнице {model.LeftByStairs}   ·   Довольство {model.Satisfaction}%";
            _start.text = "Повторить смену";
            _start.schedule.Execute(() => _start.Focus());
            _overlay.style.display = DisplayStyle.Flex;
        }

        public void Refresh(ShiftModel model, bool active, int? best = null)
        {
            int secondsLeft = (ShiftRules.ShiftTicks - model.Tick + ShiftRules.TicksPerSecond - 1) / ShiftRules.TicksPerSecond;
            _clock.text = $"{secondsLeft / 60:00}:{secondsLeft % 60:00}";
            _shiftProgress.style.width = Length.Percent((float)model.Tick / ShiftRules.ShiftTicks * 100);
            _score.text = model.Score.ToString();
            if (_artMode)
            {
                _record.text = (best ?? 0).ToString();
                if (model.Day != 0)
                    RefreshObjective(model);
            }
            UpdateSatisfaction(model.Satisfaction);
            if (!_artMode)
            {
                _phase.text = model.Finished ? "Смена окончена" : PhaseName(ShiftRules.PhaseAt(model.Tick));
                _status.text = LiftStatus(model, active);
                _cabinContents.text = model.OnBoardCount == 0 ? "Пусто" : $"{model.OnBoardCount} чел.";
                _cabinRoutes.text = CabinDestinations(model);
                _cabin.EnableInClassList("doors-open", model.State == LiftState.DoorsOpen && !model.Finished);
            }
            string weight = _artMode ? "ВЕС" : "Вес";
            string space = _artMode ? "МЕСТО" : "Место";
            bool reserved = model.CourierReservation && model.CanFitCourier;
            SetMeter(_weight, _weightFill, _weightReserve, $"{weight} {model.WeightKg} / {model.MaximumWeightKg} кг",
                model.WeightKg, model.MaximumWeightKg, reserved ? WorkWeek.CourierWeightKg : 0);
            SetMeter(_space, _spaceFill, _spaceReserve, $"{space} {model.UsedSpace} / {model.MaximumSpaceUnits}",
                model.UsedSpace, model.MaximumSpaceUnits, reserved ? WorkWeek.CourierSpace : 0);
            _pause.SetEnabled(active);

            for (int floor = 1; floor <= ShiftRules.FloorCount; floor++)
                RefreshFloor(model, floor, active);
        }

        private void RefreshObjective(ShiftModel model)
        {
            int progress = Math.Min(model.GoalProgress, model.GoalTarget);
            if (_previousProgress == progress)
                return;
            _previousProgress = progress;
            _taskPanel.EnableInClassList("done", model.GoalReached);
            _goalFill.style.width = Length.Percent(progress * 100f / model.GoalTarget);
            _taskName.text = model.GoalReached ? "Выполнено" :
                model.Goal == Assignment.Special ? "Особые пассажиры" : CareerView.GoalName(model.Goal);
            _objective.text = model.GoalReached ? $"+{WorkWeek.AssignmentPay} р." : $"{progress}/{model.GoalTarget}";
        }

        public void PositionCabin(double floor, bool moving = false, bool goingUp = false, bool boost = false)
        {
            if (!_artMode)
            {
                _cabin.style.top = Length.Percent(10f + (ShiftRules.FloorCount - (float)floor) * 20f);
                return;
            }

            Length position = Length.Percent((22f + (ShiftRules.FloorCount - (float)floor) * 45f) / 223f * 100f);
            _artLiftMarker.style.top = position;
            _artLiftDirection.EnableInClassList("boost", boost);
            _artLiftDirection.text = !moving ? "" : goingUp ? (boost ? "▲▲" : "▲") : (boost ? "▼▼" : "▼");
            _artLandingLight.style.top = position;
            _artLandingLight.style.display = moving ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void UpdateSatisfaction(int value)
        {
            if (_lastSatisfaction == value)
                return;
            _satisfaction.text = $"{value}%";
            _satisfactionPointer.style.left = Length.Percent(value);
            _satisfactionMeter.EnableInClassList("below-neutral", value < ShiftRules.InitialSatisfaction);
            if (_artMode)
            {
                bool bonus = value >= ShiftRules.PatienceBonusThreshold;
                _satisfactionMeter.EnableInClassList("bonus-active", bonus);
                _patienceBonus.text = bonus
                    ? $"Терпение +{ShiftRules.PatienceBonusSeconds} с"
                    : $"+{ShiftRules.PatienceBonusSeconds} с терпения от {ShiftRules.PatienceBonusThreshold}%";
                int mood = value < 35 ? 0 : bonus ? 2 : 1;
                _satisfactionPointer.style.backgroundImage = _satisfactionFaces[mood];
                if (_lastSatisfaction >= 0)
                {
                    _satisfactionPointer.style.scale = new Scale(Vector3.one * 1.22f);
                    _settleSatisfactionFace.ExecuteLater(155);
                }
            }
            _lastSatisfaction = value;
        }

        private static (VisualElement Shaft, VisualElement Rail) CreateArtBoard(
            VisualElement stage, RenderTexture artwork, VisualElement header)
        {
            VisualElement board = AddBox(stage, "art-board");
            board.name = "art-board";
            VisualElement picture = AddBox(board, "art-viewport");
            picture.name = "art-viewport";
            picture.pickingMode = PickingMode.Ignore;
            VisualElement shaft = AddBox(board, "art-position-shaft");
            shaft.name = "art-position-shaft";
            shaft.pickingMode = PickingMode.Ignore;
            Texture2D shaftTexture = Resources.Load<Texture2D>("Hud/position-shaft");
            shaft.style.backgroundImage = shaftTexture;
            VisualElement controls = AddBox(board, "art-controls");
            if (artwork == null)
                return (shaft, controls);

            picture.style.backgroundImage = Background.FromRenderTexture(artwork);
            float ratio = (float)artwork.width / artwork.height;
            stage.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                Rect area = evt.newRect;
                const float gap = 8;
                float shaftWidth = Mathf.Min(area.height * shaftTexture.width / shaftTexture.height, area.width * 0.13f);
                float railWidth = Mathf.Clamp(area.width - area.height * ratio - shaftWidth - 2 * gap,
                    area.width * 0.26f, area.width * 0.30f);
                float width = Mathf.Max(0, area.width - railWidth - shaftWidth - 2 * gap);
                board.style.width = area.width;
                board.style.height = area.height;
                board.style.left = 0;
                board.style.top = 0;
                picture.style.width = width;
                shaft.style.width = shaftWidth;
                controls.style.width = railWidth;
                header.style.width = area.width;
                header.EnableInClassList("compact-header", area.width < 1100);
                controls.EnableInClassList("compact-rail", area.width < 1100);
            });
            return (shaft, controls);
        }

        private void CreateArtFloorInfo(Button button, int floor)
        {
            int index = floor - 1;
            button.AddToClassList("art-floor-button");
            if (floor == 1)
                button.AddToClassList("art-floor-button-last");
            var detail = AddBox(button, "art-floor-info");
            detail.pickingMode = PickingMode.Ignore;
            _riderPortraits[index] = AddBox(detail, "art-rider-portraits");
            _riderPortraits[index].name = $"riders-{floor}";
            var header = AddBox(detail, "waiting-header");
            _queue[index] = AddLabel(header, "", "queue");
            _queue[index].name = $"waiting-{floor}";
            _transfers[index] = AddLabel(header, "", "transfer");
            var notices = AddBox(detail, "floor-notices");
            _eventNotices[index] = AddLabel(notices, "", "floor-event");
            _eventNotices[index].name = $"floor-event-{floor}";
            _stairs[index] = AddLabel(notices, "", "stair-label");
            _waitingPeople[index] = AddBox(detail, "waiting-people");
            _waitingPeople[index].name = $"waiting-people-{floor}";
        }

        private void CreateFloor(VisualElement floors, int floor)
        {
            int index = floor - 1;
            VisualElement row = AddBox(floors, "floor");
            row.name = $"floor-{floor}";
            AddLabel(row, floor.ToString(), "floor-number");

            VisualElement walking = AddBox(row, "walking");
            AddLabel(walking, "≡", "stair-icon");
            _stairs[index] = AddLabel(walking, "ЛЕСТНИЦА", "stair-label");

            VisualElement hallway = AddBox(row, "hallway");
            AddBox(hallway, "apartment-door");
            _approaching[index] = AddBox(hallway, "approach-figure");
            _approaching[index].name = $"approach-{floor}";
            AddBox(_approaching[index], "person-head");
            AddBox(_approaching[index], "person-body");

            VisualElement waiting = AddBox(row, "waiting");
            _eventNotices[index] = AddLabel(waiting, "", "floor-event");
            _eventNotices[index].name = $"floor-event-{floor}";
            VisualElement waitingHeader = AddBox(waiting, "waiting-header");
            _transfers[index] = AddLabel(waitingHeader, "", "transfer");
            _queue[index] = AddLabel(waitingHeader, "", "queue");
            _queue[index].name = $"waiting-{floor}";
            _waitingPeople[index] = AddBox(waiting, "waiting-people");
            _waitingPeople[index].name = $"waiting-people-{floor}";
            AddBox(row, "shaft");
        }

        private void CreateControl(VisualElement parent, int floor, Action<int> selectFloor)
        {
            int index = floor - 1;
            var button = new Button(() => selectFloor(floor)) { name = $"select-{floor}" };
            button.AddToClassList("floor-button");
            ApplyDisplayFont(AddLabel(button, floor.ToString(), "button-number"));
            if (!_artMode)
                _floorStates[index] = AddLabel(button, "", "button-state");
            parent.Add(button);
            _buttons[index] = button;
        }

        private void RefreshFloor(ShiftModel model, int floor, bool active)
        {
            int index = floor - 1;
            int waiting = model.WaitingAt(floor);
            int riding = model.RidingTo(floor);
            bool hasApproach = model.TryGetApproach(floor, out _, out double approach);
            if (!_artMode)
            {
                _approaching[index].style.display = hasApproach ? DisplayStyle.Flex : DisplayStyle.None;
                if (hasApproach)
                    _approaching[index].style.left = Length.Percent(11 + (float)approach * 77);
            }

            _queue[index].text = waiting > 0 ? $"Ждут {waiting}" : hasApproach ? "Подходит" : "Свободно";
            RefreshEventNotice(model, floor, waiting);
            RefreshWaitingCards(model, floor, waiting);
            var transfer = model.TransferAt(floor);
            bool recentTransfer = transfer.Tick >= 0 && model.Tick - transfer.Tick < 18;
            if (_artMode)
                _transfers[index].style.display = recentTransfer ? DisplayStyle.Flex : DisplayStyle.None;
            int reward = 0;
            if (recentTransfer && transfer.Delivered > 0)
            {
                foreach (var rider in model.AlightingsAt(floor))
                    if (rider.Tick == transfer.Tick)
                        reward += rider.Passenger.Reward;
            }
            _transfers[index].text = recentTransfer
                ? TransferText(transfer.Boarded, transfer.Delivered, reward)
                : "";
            _transfers[index].EnableInClassList("rewarded", reward > 0);
            _queue[index].EnableInClassList("has-call", waiting > 0);
            int lastDeparture = model.LastDepartureAt(floor);
            bool leaving = lastDeparture >= 0 && model.Tick - lastDeparture < 18;
            _stairs[index].EnableInClassList("leaving", leaving);
            _stairs[index].text = leaving ? "УХОД ПО ЛЕСТНИЦЕ" : "ЛЕСТНИЦА";
            if (_artMode)
                _stairs[index].style.display = leaving ? DisplayStyle.Flex : DisplayStyle.None;

            bool selected = active && model.State == LiftState.Moving && model.TargetFloor == floor;
            Button button = _buttons[index];
            button.SetEnabled(active && model.CanSelectFloor(floor));
            button.EnableInClassList("called", waiting > 0);
            button.EnableInClassList("destination", riding > 0);
            button.EnableInClassList("selected", selected);
            button.EnableInClassList("queued", active && !selected && model.IsScheduledStop(floor));
            if (_artMode)
            {
                RefreshRiderPortraits(model, floor);
                _queue[index].style.display = waiting > 0 || hasApproach ? DisplayStyle.Flex : DisplayStyle.None;
            }
            else if (riding > 0 && waiting > 0)
                _floorStates[index].text = $"Едут {riding}  ·  Ждут {waiting}";
            else if (riding > 0)
                _floorStates[index].text = $"Едут {riding}";
            else
                _floorStates[index].text = waiting > 0 ? $"Ждут {waiting}" : "";
        }

        private void RefreshEventNotice(ShiftModel model, int floor, int waiting)
        {
            Label notice = _eventNotices[floor - 1];
            string text = "";
            if (!model.Finished && model.TryGetEventNotice(floor, out var upcoming))
            {
                int seconds = (upcoming.Tick - model.Tick + ShiftRules.TicksPerSecond - 1) / ShiftRules.TicksPerSecond;
                string prefix = (model.Upgrades & Upgrade.Radio) != 0 ? "Рация · " : "";
                text = $"{prefix}{EventName(upcoming.Kind)} через {seconds} с";
            }
            else if (!model.Finished)
            {
                for (int i = 0; i < waiting; i++)
                {
                    var passenger = model.WaitingPassengerAt(floor, i);
                    if (passenger.Kind == PassengerKind.Resident)
                        continue;
                    text = EventName(passenger.Kind);
                    if (passenger.Kind == PassengerKind.Courier)
                    {
                        if (model.PrioritizeCouriers)
                            text += model.CanFitCourier ? " · приоритет" : " · нет места";
                        text += $" · {passenger.PatienceTicks / ShiftRules.TicksPerSecond} с";
                    }
                    if (passenger.Kind == PassengerKind.Mover && (model.Upgrades & Upgrade.Platform) != 0)
                        text += " · платформа";
                    break;
                }
            }
            if (floor == 1 && model.CourierReservation && text.Length == 0)
                text = model.CanFitCourier ? "Резерв для курьера" : "Курьеру не хватает места";
            notice.text = text;
            notice.style.display = text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static string EventName(PassengerKind kind) => kind switch
        {
            PassengerKind.Mover => "Переезд",
            PassengerKind.PartyGuest => "Гости",
            PassengerKind.Courier => "Курьер",
            _ => ""
        };

        private void RefreshRiderPortraits(ShiftModel model, int floor)
        {
            VisualElement row = _riderPortraits[floor - 1];
            int slot = 0;
            for (int i = 0; i < model.OnBoardCount; i++)
            {
                PassengerCall passenger = model.RidingPassengerAt(i);
                if (passenger.Destination != floor)
                    continue;
                if (slot == row.childCount)
                {
                    var image = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                    image.AddToClassList("art-rider-face");
                    row.Add(image);
                }
                ((Image)row[slot++]).sprite = _portrait(passenger);
            }
            while (row.childCount > slot)
                row.RemoveAt(row.childCount - 1);
            row.style.display = slot > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void ApplyDisplayFont(VisualElement element)
        {
            if (_displayFont != null)
                element.style.unityFontDefinition = FontDefinition.FromFont(_displayFont);
        }

        private void RefreshWaitingCards(ShiftModel model, int floor, int count)
        {
            VisualElement cards = _waitingPeople[floor - 1];
            Span<int> indices = stackalloc int[ElevatorArtwork.MaxVisibleInQueue];
            int shown = _artMode ? ElevatorArtwork.GetVisibleWaitingIndices(model, floor, indices) : count;
            int overflow = count - shown;
            int labels = shown + (!_artMode && overflow > 0 ? 1 : 0);
            while (cards.childCount > labels)
                cards.RemoveAt(cards.childCount - 1);
            while (cards.childCount < labels)
                cards.Add(new WaitingCard(showPatience: !_artMode));

            for (int index = 0; index < shown; index++)
            {
                var card = (WaitingCard)cards[index];
                int queueIndex = _artMode ? indices[index] : index;
                PassengerCall passenger = model.WaitingPassengerAt(floor, queueIndex);
                string eventLabel = passenger.Kind switch
                {
                    PassengerKind.Mover => "Коробки · ",
                    PassengerKind.PartyGuest => "Гость · ",
                    PassengerKind.Courier => "Курьер · ",
                    _ => ""
                };
                string direction = passenger.Destination > passenger.Origin ? "↑" : "↓";
                string fullLoad = $"{direction} {eventLabel}{passenger.WeightKg} кг · {passenger.SpaceUnits} м.";
                card.Load.text = _artMode ? $"{direction} {passenger.WeightKg}кг · {passenger.SpaceUnits}м." : fullLoad;
                card.Reward.text = _artMode ? $"+{passenger.Reward}" : $"+{passenger.Reward} очк.";
                if (_artMode)
                {
                    card.EnableInClassList("event-passenger", passenger.Kind != PassengerKind.Resident);
                    card.tooltip = $"{fullLoad} · +{passenger.Reward} очков";
                }
                card.Reward.style.display = DisplayStyle.Flex;
                if (card.Patience != null)
                {
                    float remaining = (float)model.PatienceRemainingAt(floor, queueIndex) / passenger.PatienceTicks;
                    card.Patience.style.width = Length.Percent(remaining * 100);
                    card.Patience.EnableInClassList("urgent", remaining <= 0.25f);
                    card.Patience.EnableInClassList("warning", remaining <= 0.5f);
                }
            }
            if (!_artMode && overflow > 0)
            {
                var extra = (WaitingCard)cards[shown];
                extra.Load.text = $"+{overflow} в очереди";
                extra.Reward.style.display = DisplayStyle.None;
            }
        }

        private static string TransferText(int boarded, int delivered, int reward)
        {
            string entry = boarded == 1 ? "Сел 1" : $"Сели {boarded}";
            string exit = delivered == 1 ? "Вышел 1" : $"Вышли {delivered}";
            if (reward > 0)
                exit += $" · +{reward} очк.";
            if (boarded == 0)
                return exit;

            return delivered == 0 ? entry : $"{entry} · {exit}";
        }

        private static string CabinDestinations(ShiftModel model)
        {
            string destinations = "";
            for (int floor = 1; floor <= ShiftRules.FloorCount; floor++)
            {
                int count = model.RidingTo(floor);
                if (count == 0)
                    continue;

                string stop = count == 1 ? floor.ToString() : $"{floor}×{count}";
                destinations += destinations.Length == 0 ? stop : $" · {stop}";
            }

            return destinations.Length == 0 ? "—" : $"→ {destinations}";
        }

        private static (Label Label, VisualElement Fill, VisualElement Reserve) CreateMeter(VisualElement parent, string name)
        {
            Label label = AddLabel(parent, "", "capacity-label");
            label.name = name;
            VisualElement track = AddBox(parent, "capacity-track");
            var reserve = AddBox(track, "capacity-reserve");
            reserve.name = name + "-reserve";
            return (label, AddBox(track, "capacity-fill"), reserve);
        }

        private static void SetMeter(Label label, VisualElement fill, VisualElement reserve, string value,
            int used, int limit, int reserved)
        {
            label.text = value;
            reserve.style.width = Length.Percent(100f * Math.Min(reserved, limit - used) / limit);
            fill.style.width = Length.Percent(100f * used / limit);
            fill.EnableInClassList("full", used == limit);
        }

        private static string PhaseName(TrafficPhase phase)
        {
            return phase switch
            {
                TrafficPhase.Quiet => "ТИХОЕ НАЧАЛО",
                TrafficPhase.Building => "ПОТОК РАСТЁТ",
                TrafficPhase.Rush => "ЧАС ПИК",
                TrafficPhase.FinalRush => "ФИНАЛЬНЫЙ НАПЛЫВ",
                _ => ""
            };
        }

        private static string LiftStatus(ShiftModel model, bool active)
        {
            if (!active)
                return "Лифт остановлен";
            if (model.Direction != 0)
            {
                string route = "";
                for (int floor = model.CurrentFloor + model.Direction; floor >= 1 && floor <= ShiftRules.FloorCount; floor += model.Direction)
                {
                    if (model.IsScheduledStop(floor))
                        route += route.Length == 0 ? floor.ToString() : $" → {floor}";
                }
                if (model.State == LiftState.DoorsOpen)
                    return $"Двери открыты · далее {route}";
                if (route.Contains('→'))
                    return $"Маршрут {route}";
            }
            if (model.State == LiftState.Moving)
                return $"Едет на {model.TargetFloor}-й этаж";
            if (model.State == LiftState.DoorsOpen)
                return "Двери открыты";

            return $"Лифт на {model.CurrentFloor}-м этаже";
        }

        private static VisualElement AddBox(VisualElement parent, string className)
        {
            var element = new VisualElement();
            element.AddToClassList(className);
            parent.Add(element);
            return element;
        }

        private static Label AddLabel(VisualElement parent, string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            parent.Add(label);
            return label;
        }
    }
}
