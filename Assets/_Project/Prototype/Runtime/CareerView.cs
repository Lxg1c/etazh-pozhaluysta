using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Etazh.Prototype
{
    internal sealed class CareerView
    {
        private static readonly string[] Days = { "ПН", "ВТ", "СР", "ЧТ", "ПТ", "СБ", "ВС" };
        private static readonly (string Title, string News, string Tip)[] Briefs =
        {
            ("Первый день", "Я Лена с четвёртого. Сегодня въезжаю! К полудню привезут коробки. Надеюсь, в лифте хватит места.",
                "Ты выбираешь конечный этаж. Остановки по пути позволяют забрать попутчиков, но каждая отнимает время."),
            ("Переезд", "Мебель везут в четыре захода. Соседи тоже ждут доставки. Сможешь освободить кабину к приезду грузчиков?",
                "Каждый груз на первом этаже занимает три места и весит 100 кг."),
            ("Пять доставок", "Заказала угощение на новоселье. Сегодня в дом приедут пять курьеров. Все торопятся!",
                "Сегодня до выполнения поручения курьеры едут в приоритете даже без модуля."),
            ("Новоселье", "Спасибо за помощь с переездом! Весь вечер с четвёртого будут расходиться гости. Жди три компании по три человека.",
                "Гости едут с четвёртого на первый. Если дождаться всей компании, хватит одной поездки."),
            ("Утренний пик", "Все опаздывают на работу, а последние гости ещё у меня. Внизу уже ждут такси.",
                "На спуске можно забрать сразу несколько соседей. Стрелка вниз отмечает тех, кому по пути."),
            ("Ливень", "На улице льёт как из ведра. Все бегут домой с пакетами, внизу даже зонты поставить негде.",
                "Засчитываются все поездки с первого этажа, включая курьера и жильца с коробками."),
            ("Весь дом", "Финал недели! Ещё два переезда, три доставки и шесть гостей. Сегодня лифт нужен всем.",
                "Курьеры и грузы ждут на первом, гости — на четвёртом. Их карточки выделены золотым.")
        };

        private readonly VisualElement _screen;
        private readonly VisualElement _canvas;
        private readonly Career _career;
        private readonly ElevatorArtwork _art;
        private readonly Action _start;
        private readonly Action _menu;
        private readonly Action _purchase;
        private Action _cancelPurchase;
        private readonly Font _pixel;
        private bool _results;
        private int _refund;

        public CareerView(VisualElement root, Texture2D lobby, ElevatorArtwork art, Career career,
            Action start, Action menu, int refund, Action purchase)
        {
            _career = career;
            _art = art;
            _start = start;
            _menu = menu;
            _purchase = purchase;
            _refund = refund;
            _pixel = Resources.Load<Font>("Fonts/PressStart2P-Regular");
            _screen = Box(root, "career-screen");
            _screen.name = "career-screen";
            _screen.styleSheets.Add(Resources.Load<StyleSheet>("Career"));
            MenuStyle.Apply(_screen);
            _screen.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("Fonts/LiberationSans"));
            _screen.style.backgroundImage = lobby;
            _canvas = Box(Box(_screen, "career-shade"), "career-canvas");
            _screen.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                float scale = Mathf.Min(evt.newRect.width / 1280, evt.newRect.height / 720);
                _canvas.style.scale = new Scale(new Vector3(scale, scale, 1));
                _canvas.style.left = (evt.newRect.width - 1280 * scale) / 2;
                _canvas.style.top = (evt.newRect.height - 720 * scale) / 2;
            });
            _screen.RegisterCallback<NavigationCancelEvent>(evt =>
            {
                evt.StopPropagation();
                if (_cancelPurchase != null)
                    _cancelPurchase();
                else if (_results)
                    ShowDay();
                else
                    _menu();
            });
            Hide();
        }

        public void Hide() => _screen.style.display = DisplayStyle.None;

        internal static string GoalName(Assignment goal) => goal switch
        {
            Assignment.Movers => "Перевези грузы",
            Assignment.Couriers => "Доставь курьеров",
            Assignment.Guests => "Развези гостей",
            Assignment.Downstairs => "Отвези на первый",
            Assignment.FromLobby => "Забери с первого",
            Assignment.Special => "Доставь особых пассажиров",
            _ => "Развези пассажиров"
        };

        public void ShowDay()
        {
            if (_refund > 0)
                CareerSave.Store(_career);
            DrawDay(_refund > 0 ? $"Возврат за прежнее оборудование   +{_refund} р." : null, null);
            _refund = 0;
        }

        private void DrawDay(string message, Upgrade? selected)
        {
            _screen.style.display = DisplayStyle.Flex;
            _results = false;
            _canvas.Clear();
            int day = _career.Day;
            var brief = Briefs[day - 1];
            var goal = WorkWeek.TaskFor(day);
            var board = Box(_canvas, "career-board");
            MenuStyle.Frame(board);
            var top = Box(board, "career-line");
            Pixel(top, $"НЕДЕЛЯ {_career.Week}", "career-heading");
            var calendar = Box(top, "career-row");
            for (int i = 0; i < Days.Length; i++)
            {
                var stamp = Text(calendar, Days[i], "day-stamp");
                stamp.EnableInClassList("past", i < day - 1);
                stamp.EnableInClassList("today", i == day - 1);
            }
            Pixel(top, $"{_career.Money} Р.", "wallet").name = "career-money";
            var body = Box(board, "career-body");
            var left = Box(body, "briefing");
            Text(left, $"СМЕНА {day} ИЗ 7    /    5 МИНУТ", "caption");
            Pixel(left, brief.Title, "day-title").name = "career-day";
            var note = Box(left, "letter");
            var image = new Image
            {
                sprite = _art.PortraitFor(new PassengerCall(0, 1, 4, 100, 3, PassengerKind.Mover)),
                scaleMode = ScaleMode.ScaleToFit
            };
            image.AddToClassList("neighbor");
            note.Add(image);
            var words = Box(note, "letter-body");
            Text(words, "ЛЕНА  /  4-Й ЭТАЖ", "signature");
            Text(words, day == 1 && _career.Week > 1
                ? "Снова понедельник! В подъезде пока тихо. Сегодня мне ещё привезут коробки, загляни на первый этаж." : brief.News, "letter-text");
            var task = Box(left, "assignment");
            Text(task, $"ПОРУЧЕНИЕ    +{WorkWeek.AssignmentPay} р.", "caption");
            Text(task, $"{GoalName(goal.Goal)}  ·  {goal.Target}", "objective").name = "career-task";
            string tip = day == 2 && (_career.Installed & Upgrade.Platform) != 0
                ? $"С платформой груз занимает {WorkWeek.PlatformSpace} места и весит 100 кг."
                : brief.Tip;
            Text(left, tip, "brief-tip").name = "career-tip";
            Text(left, $"За пассажира +{WorkWeek.PayPerPassenger} р.   /   За довольство до 100 р.", "pay-tip");

            var shop = Box(body, "workshop");
            DrawLift(shop);
            var title = Box(shop, "career-line");
            Pixel(title, "МОДУЛИ", "shop-title");
            Text(title, $"Установлено  {_career.UsedSlots} / {WorkWeek.Slots}", "slots").name = "module-slots";
            Button focus = null;
            foreach (var item in WorkWeek.Shop)
            {
                Button button = ShopItem(shop, item);
                if (item == selected && button.enabledSelf)
                    focus = button;
            }
            Text(shop, message ?? (_career.UsedSlots == WorkWeek.Slots
                ? "Оба слота заняты. Замена бесплатна."
                : "Покупка с установкой. Замена бесплатна."), "workshop-tip").name = "shop-message";

            var bottom = Box(board, "career-line");
            ActionButton(bottom, "В меню", "career-back", _menu);
            Text(bottom, _career.Completed == 0 ? "После смены деньги и прогресс сохранятся" :
                $"Выполнено поручений за карьеру   {_career.Missions} из {_career.Completed}", "career-stats");
            Button play = ActionButton(bottom, "Начать смену", "career-start", _start, true);
            Focus(focus ?? play);
        }

        private static string TimePerFloor(int level, bool engine = false)
        {
            int ticks = WorkWeek.TravelTicks(level) - (engine ? WorkWeek.EngineSavingTicks : 0);
            return $"{ticks / ShiftRules.TicksPerSecond},{ticks % ShiftRules.TicksPerSecond} с";
        }

        private void DrawLift(VisualElement shop)
        {
            int level = _career.Level;
            int? price = _career.NextLevelPrice;
            var panel = Box(shop, "lift-panel");
            var capacity = Box(panel, "career-line");
            var details = Box(capacity, "lift-details");
            Pixel(details, $"КАБИНА   УР. {level}", "shop-title").name = "lift-level";
            var stats = Box(details, "career-row");
            string weight = $"{WorkWeek.WeightLimit(level)} кг";
            string space = $"{WorkWeek.SpaceLimit(level)}";
            if (price.HasValue)
            {
                weight += $" → {WorkWeek.WeightLimit(level + 1)} кг";
                space += $" → {WorkWeek.SpaceLimit(level + 1)}";
            }
            Text(stats, weight, "lift-limit").name = "lift-weight";
            Text(stats, $"Места  {space}", "lift-limit").name = "lift-space";
            UpgradeButton(capacity, "lift-upgrade", price, () =>
            {
                if (!_career.TryLevelUp())
                    return;
                _purchase();
                CareerSave.Store(_career);
                DrawDay($"Кабина улучшена до уровня {_career.Level}   ·   −{price} р.", null);
            });

            var speed = Box(panel, "career-line");
            speed.AddToClassList("speed-line");
            var timing = Box(speed, "lift-details");
            int speedLevel = _career.SpeedLevel;
            int? speedPrice = _career.NextSpeedPrice;
            Pixel(timing, $"СКОРОСТЬ   УР. {speedLevel}", "shop-title").name = "speed-level";
            string duration = TimePerFloor(speedLevel);
            if (speedPrice.HasValue)
                duration += $" → {TimePerFloor(speedLevel + 1)}";
            Text(timing, duration + " на этаж", "lift-limit").name = "speed-time";
            UpgradeButton(speed, "speed-upgrade", speedPrice, () =>
            {
                if (!_career.TryImproveSpeed())
                    return;
                _purchase();
                CareerSave.Store(_career);
                DrawDay($"Скорость улучшена до уровня {_career.SpeedLevel}   ·   −{speedPrice} р.", null);
            });
        }

        private void UpgradeButton(VisualElement row, string name, int? price, Action action)
        {
            var upgrade = MenuStyle.Key(row, name, price.HasValue ? $"Улучшить · {price} р." : "Максимум",
                action, compact: true);
            upgrade.SetEnabled(price.HasValue && _career.Money >= price.Value);
        }

        private Button ShopItem(VisualElement shop, Upgrade item)
        {
            (string title, string effect) = item switch
            {
                Upgrade.Engine => ("Двигатель", $"От {WorkWeek.EnginePassengers} пассажиров · {TimePerFloor(_career.SpeedLevel, true)} на этаж"),
                Upgrade.Doors => ("Быстрые двери", "Остановка  0,7 → 0,6 с"),
                Upgrade.Platform => ("Складная платформа", $"Груз занимает {WorkWeek.PlatformSpace} места вместо 3"),
                Upgrade.Priority => ("Приоритет курьеров", "Во все дни лифт оставляет место и 50 кг"),
                _ => ("Рация", $"Сигнал о событии за {WorkWeek.NoticeSeconds} с")
            };
            bool owned = (_career.Owned & item) != 0;
            bool installed = (_career.Installed & item) != 0;
            int price = WorkWeek.Price(item);
            var row = Box(shop, "shop-item");
            row.EnableInClassList("installed", installed);
            var info = Box(row, "shop-info");
            Text(info, title, "item-title");
            Text(info, effect, "item-effect");
            string label = installed ? "Снять" : owned ? "Установить" : $"{price} р.";
            void Apply()
            {
                if (!_career.TryToggle(item))
                    return;
                if (!owned)
                    _purchase();
                CareerSave.Store(_career);
                string result = installed ? "Снято" : owned ? "Установлено" : $"Установлено   −{price} р.";
                DrawDay($"{title}   ·   {result}", item);
            }
            Button button = null;
            button = ActionButton(row, label, $"shop-{item}", () =>
            {
                if (owned)
                    Apply();
                else
                    ConfirmPurchase(button, title, effect, price, Apply);
            });
            button.SetEnabled(installed || (_career.UsedSlots < WorkWeek.Slots && (owned || _career.Money >= price)));
            return button;
        }

        private void ConfirmPurchase(Button source, string title, string effect, int price, Action buy)
        {
            if (_cancelPurchase != null)
                return;
            VisualElement board = _canvas.Q(className: "career-board");
            board.SetEnabled(false);
            var shade = Box(_canvas, "purchase-shade");
            shade.name = "purchase-dialog";
            var card = Box(shade, "purchase-card");
            MenuStyle.Frame(card);
            Pixel(card, "КУПИТЬ МОДУЛЬ?", "shop-title");
            var item = Box(card, "assignment");
            Text(item, title, "objective").name = "purchase-name";
            Text(item, effect, "item-effect");
            Text(card, $"После покупки останется  {_career.Money - price} р.", "brief-tip").name = "purchase-balance";
            Text(card, $"Модуль займёт слот {_career.UsedSlots + 1} из {WorkWeek.Slots}. Замена бесплатна.", "workshop-tip");
            var actions = Box(card, "career-line");
            void Close(bool confirmed)
            {
                if (shade.parent == null)
                    return;
                _cancelPurchase = null;
                shade.RemoveFromHierarchy();
                board.SetEnabled(true);
                if (confirmed)
                    buy();
                else
                    source.Focus();
            }
            _cancelPurchase = () => Close(false);
            var cancel = MenuStyle.Key(actions, "purchase-cancel", "Отмена", _cancelPurchase, compact: true);
            MenuStyle.Key(actions, "purchase-confirm", $"Купить за {price} р.", () => Close(true), true, true);
            cancel.Focus();
        }

        public void ShowResults(ShiftModel shift, PaySlip pay)
        {
            _screen.style.display = DisplayStyle.Flex;
            _results = true;
            _canvas.Clear();
            var card = Box(_canvas, "pay-card");
            MenuStyle.Frame(card);
            bool sunday = shift.Day == WorkWeek.Days;
            Text(card, $"{Days[shift.Day - 1]}    /    {Briefs[shift.Day - 1].Title}    /    Счёт {shift.Score}", "caption");
            Pixel(card, sunday ? "Неделя завершена!" : "Смена завершена", "day-title");
            Text(card, $"Доставлено {shift.Delivered}   ·   По лестнице {shift.LeftByStairs}   ·   Довольство {shift.Satisfaction}%", "brief-tip");
            var goal = Box(card, "assignment");
            Text(goal, shift.GoalReached ? "ПОРУЧЕНИЕ ВЫПОЛНЕНО" : "ПОРУЧЕНИЕ НЕ ВЫПОЛНЕНО", "caption");
            Text(goal, $"{GoalName(shift.Goal)}   ·   Цель {shift.GoalTarget}   ·   Итог {shift.GoalProgress}", "objective");
            Line(card, $"Зарплата   ·   {shift.Delivered} × {WorkWeek.PayPerPassenger} р.", pay.Wages);
            Line(card, $"Среднее довольство   ·   {shift.AverageSatisfaction}%", pay.Bonus);
            Line(card, "За поручение", pay.Assignment);
            var total = Box(card, "pay-total");
            Pixel(total, $"+{pay.Total} Р.", "career-heading").name = "career-earned";
            Text(total, $"На счету   {_career.Money} р.", "objective");
            Text(card, sunday ? "Покупки остаются с тобой на следующей неделе." :
                $"Завтра — {Briefs[shift.Day].Title.ToLowerInvariant()}. Загляни в мастерскую перед сменой.", "workshop-tip");
            var actions = Box(card, "career-line");
            ActionButton(actions, "В меню", "career-back", _menu);
            Focus(ActionButton(actions, sunday ? "Новая неделя" : "Следующий день", "career-next", ShowDay, true));
        }

        private static void Line(VisualElement parent, string title, int amount)
        {
            var line = Box(parent, "pay-line");
            Text(line, title, "item-title");
            Text(line, $"+{amount} р.", "item-title");
        }

        private static void Focus(Button button) => button.schedule.Execute(() => button.Focus());

        private static VisualElement Box(VisualElement parent, string style)
        {
            var element = new VisualElement();
            element.AddToClassList(style);
            parent.Add(element);
            return element;
        }

        private Label Pixel(VisualElement parent, string text, string style)
        {
            var label = Text(parent, text, style);
            label.style.unityFontDefinition = FontDefinition.FromFont(_pixel);
            return label;
        }

        private static Label Text(VisualElement parent, string text, string style)
        {
            var label = new Label(text);
            label.AddToClassList(style);
            parent.Add(label);
            return label;
        }

        private static Button ActionButton(VisualElement parent, string label, string name, Action action, bool primary = false)
        {
            return MenuStyle.Key(parent, name, label, action, primary, parent.ClassListContains("shop-item"));
        }
    }
}
