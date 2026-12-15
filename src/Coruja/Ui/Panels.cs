using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Coruja.Logic;

namespace Coruja.Ui
{
    /// <summary>Caixinha que abre numa orelha e fecha sozinha ao clicar fora.</summary>
    public abstract class EarPanel
    {
        public Popup Popup { get; }
        protected StackPanel Body { get; } = new() { Margin = new Thickness(14) };

        protected EarPanel(UIElement target)
        {
            var border = new Border
            {
                Child = Body,
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                MinWidth = 300,
            };
            Popup = new Popup
            {
                Child = border,
                PlacementTarget = target,
                Placement = PlacementMode.Top,
                StaysOpen = false,
                AllowsTransparency = true,
                PopupAnimation = PopupAnimation.Fade,
            };
            Popup.Opened += (_, _) => OnOpened();
            Popup.Closed += (_, _) => OnClosed();
        }

        public bool IsOpen => Popup.IsOpen;

        /// <summary>Abre acima da orelha (ou fecha, se já estiver aberto).</summary>
        public void Toggle(Rect ear)
        {
            if (Popup.IsOpen)
            {
                Popup.IsOpen = false;
                return;
            }
            Popup.PlacementRectangle = ear;
            Popup.IsOpen = true;
        }

        public void Close() => Popup.IsOpen = false;

        protected virtual void OnOpened() { }
        protected virtual void OnClosed() { }

        protected TextBlock Title(string text)
        {
            var t = new TextBlock { Text = text, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 10) };
            Body.Children.Add(t);
            return t;
        }

        protected StackPanel Row(params object[] items)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            foreach (var item in items)
            {
                var element = item as UIElement ?? new TextBlock { Text = item.ToString(), VerticalAlignment = VerticalAlignment.Center };
                if (element is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 8, 0);
                row.Children.Add(element);
            }
            Body.Children.Add(row);
            return row;
        }

        protected static ComboBox Combo(params string[] items)
        {
            var c = new ComboBox { MinWidth = 70 };
            foreach (var i in items) c.Items.Add(i);
            return c;
        }
    }

    /// <summary>Orelha direita (brinco): quando a coruja deve dormir.</summary>
    public sealed class SleepPanel : EarPanel
    {
        private readonly CorujaApp _app;
        private readonly RadioButton[] _modes;
        private readonly ComboBox _hours = Combo(Enumerable.Range(0, 13).Select(h => $"{h} h").ToArray());
        private readonly ComboBox _minutes = Combo(Enumerable.Range(0, 12).Select(m => $"{m * 5} min").ToArray());
        private readonly ComboBox _clockHour = Combo(Enumerable.Range(0, 24).Select(h => $"{h:00}").ToArray());
        private readonly ComboBox _clockMinute = Combo(Enumerable.Range(0, 12).Select(m => $"{m * 5:00}").ToArray());
        private readonly StackPanel _timerRow;
        private readonly StackPanel _clockRow;
        private readonly TextBlock _status = new() { Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 10) };
        private readonly Button _apply = new() { Padding = new Thickness(12, 4, 12, 4), IsDefault = true };
        private readonly DispatcherTimer _live = new() { Interval = TimeSpan.FromSeconds(1) };
        private bool _loading;

        public SleepPanel(UIElement target, CorujaApp app) : base(target)
        {
            _app = app;
            Title("Quando a coruja deve dormir?");

            _modes = new[] { "Sem limite", "Temporizador", "Horário" }
                .Select((text, i) => new RadioButton { Content = text, GroupName = "modo", Tag = i })
                .ToArray();
            foreach (var r in _modes) r.Checked += (_, _) => ModeChanged();
            Row(_modes.Cast<object>().ToArray());

            _timerRow = Row("Dormir em", _hours, _minutes);
            _clockRow = Row("Dormir às", _clockHour, ":", _clockMinute);
            foreach (var c in new[] { _hours, _minutes, _clockHour, _clockMinute })
                c.SelectionChanged += (_, _) => ValuesChanged();

            Body.Children.Add(_status);
            _apply.Click += (_, _) => Apply();
            Body.Children.Add(_apply);

            _live.Tick += (_, _) => Refresh();
        }

        protected override void OnOpened()
        {
            var d = _app.Settings.Data;
            _loading = true;
            _modes[(int)_app.Settings.Mode].IsChecked = true;
            _hours.SelectedIndex = Math.Min(12, d.TimerMinutes / 60);
            _minutes.SelectedIndex = d.TimerMinutes % 60 / 5;
            _clockHour.SelectedIndex = d.ClockMinutes / 60;
            _clockMinute.SelectedIndex = d.ClockMinutes % 60 / 5;
            _loading = false;
            Refresh();
            _live.Start();
        }

        protected override void OnClosed() => _live.Stop();

        private void ModeChanged()
        {
            if (_loading) return;
            var mode = _modes.First(r => r.IsChecked == true);
            _app.Settings.Data.Mode = (int)mode.Tag;
            _app.Settings.Save();
            _app.UpdateGem();
            Refresh();
        }

        private void ValuesChanged()
        {
            if (_loading) return;
            var d = _app.Settings.Data;
            d.TimerMinutes = Math.Max(5, Math.Max(0, _hours.SelectedIndex) * 60 + Math.Max(0, _minutes.SelectedIndex) * 5);
            d.ClockMinutes = Math.Max(0, _clockHour.SelectedIndex) * 60 + Math.Max(0, _clockMinute.SelectedIndex) * 5;
            _app.Settings.Save();
            Refresh();
        }

        /// <summary>Salva e acorda a coruja com o limite escolhido (ou reinicia a contagem).</summary>
        private void Apply()
        {
            ValuesChanged();
            _app.Wake();
            Close();
        }

        private void Refresh()
        {
            var mode = _app.Settings.Mode;
            _timerRow.Visibility = mode == LimitMode.Timer ? Visibility.Visible : Visibility.Collapsed;
            _clockRow.Visibility = mode == LimitMode.Clock ? Visibility.Visible : Visibility.Collapsed;
            _apply.Content = _app.Keeper.Active ? "Aplicar" : "Acordar a coruja";
            _status.Text = _app.StatusText;
        }
    }

    /// <summary>Orelha esquerda: liga/desliga as animações e escolhe as opções e o tamanho.</summary>
    public sealed class AnimationPanel : EarPanel
    {
        private static readonly (string Name, Activity Activity)[] Playable =
        {
            ("Carinha de filhote", Activity.Puppy), ("Piar", Activity.Hoot), ("Bater asas", Activity.Flap),
            ("Pulinho", Activity.Hop), ("Olhar em volta", Activity.LookAround), ("Bocejar", Activity.Yawn),
            ("Descansar no ninho", Activity.Nest), ("Passear", Activity.Walking), ("Café", Activity.Coffee),
            ("Almoço", Activity.Lunch), ("Lanche", Activity.Snack), ("Festa de sexta", Activity.Party),
            ("Nascer do sol", Activity.Sunrise), ("Pôr do sol", Activity.Dusk),
            ("Susto", Activity.Startle), ("Cafuné", Activity.HeadPat), ("Cócegas", Activity.Tickle),
            ("Tontura", Activity.Dizzy), ("Cochilo", Activity.Doze), ("Você voltou", Activity.WelcomeBack),
            ("Pedir água", Activity.Water), ("Levantar e alongar", Activity.Stretch), ("Comemorar", Activity.Celebrate),
        };

        private static readonly int[] WaterChoices = { 30, 45, 60, 90 };
        private static readonly int[] StretchChoices = { 30, 45, 50, 60 };

        private readonly CorujaApp _app;
        private readonly CheckBox _master = new() { Content = "Animações ligadas", Margin = new Thickness(0, 0, 0, 8) };
        private readonly CheckBox _walking = new() { Content = "Passear pela tela", Margin = new Thickness(0, 0, 0, 8) };
        private readonly CheckBox _attention = new() { Content = "Chamar atenção de vez em quando", Margin = new Thickness(0, 0, 0, 8) };
        private readonly CheckBox _schedule = new() { Content = "Animações por horário (café, almoço, lanche, sol)", Margin = new Thickness(0, 0, 0, 8) };
        private readonly CheckBox _mouse = new() { Content = "Reagir ao mouse (susto, cócegas, tontura)", Margin = new Thickness(0, 0, 0, 8) };
        private readonly CheckBox _away = new() { Content = "Cochilar quando eu sair e comemorar na volta", Margin = new Thickness(0, 0, 0, 8) };
        private readonly CheckBox _water = new() { Content = "Lembrete de água", VerticalAlignment = VerticalAlignment.Center };
        private readonly ComboBox _waterMinutes = Combo(WaterChoices.Select(m => $"a cada {m} min").ToArray());
        private readonly CheckBox _stretch = new() { Content = "Levantar e alongar", VerticalAlignment = VerticalAlignment.Center };
        private readonly ComboBox _stretchMinutes = Combo(StretchChoices.Select(m => $"a cada {m} min").ToArray());
        private readonly Button _focus = new() { Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 0, 10) };
        private readonly TextBlock _mood = new() { Margin = new Thickness(0, 0, 0, 6) };
        private readonly TextBlock _friendship = new() { Margin = new Thickness(0, 0, 0, 6), TextWrapping = TextWrapping.Wrap, MaxWidth = 300 };
        private readonly ComboBox _accessory = new() { MinWidth = 110 };
        private readonly ComboBox _size = Combo(Enum.GetValues(typeof(OwlSize)).Cast<OwlSize>().Select(s => s.Title()).ToArray());
        private readonly ComboBox _play = Combo(new[] { "Ver uma animação agora…" }.Concat(Playable.Select(p => p.Name)).ToArray());
        private bool _loading;

        public AnimationPanel(UIElement target, CorujaApp app) : base(target)
        {
            _app = app;
            Title("Animações");
            foreach (var box in new[] { _master, _walking, _attention, _schedule, _mouse, _away })
            {
                Body.Children.Add(box);
                box.Checked += (_, _) => OptionsChanged();
                box.Unchecked += (_, _) => OptionsChanged();
            }
            Row(_water, _waterMinutes);
            _water.Checked += (_, _) => OptionsChanged();
            _water.Unchecked += (_, _) => OptionsChanged();
            _waterMinutes.SelectionChanged += (_, _) => OptionsChanged();
            Row(_stretch, _stretchMinutes);
            _stretch.Checked += (_, _) => OptionsChanged();
            _stretch.Unchecked += (_, _) => OptionsChanged();
            _stretchMinutes.SelectionChanged += (_, _) => OptionsChanged();

            // foco (pomodoro)
            _focus.Click += (_, _) =>
            {
                _app.ToggleFocus();
                Close();
            };
            Body.Children.Add(_focus);

            // humor do dia e amizade
            Body.Children.Add(_mood);
            Body.Children.Add(_friendship);
            Row("Usando", _accessory);
            _accessory.SelectionChanged += (_, _) => AccessoryChanged();
            Row("Tamanho", _size);
            _size.SelectionChanged += (_, _) => SizeChanged();

            _play.Margin = new Thickness(0, 0, 0, 10);
            _play.SelectionChanged += (_, _) => PlayChosen();
            Body.Children.Add(_play);

            Body.Children.Add(new TextBlock
            {
                Text = "Desligadas, a coruja fica parada e não usa processamento.",
                Foreground = Brushes.Gray,
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 300,
            });
        }

        protected override void OnOpened()
        {
            var d = _app.Settings.Data;
            _loading = true;
            _master.IsChecked = d.AnimationsOn;
            _walking.IsChecked = d.WalkingOn;
            _attention.IsChecked = d.AttentionOn;
            _schedule.IsChecked = d.ScheduleOn;
            _mouse.IsChecked = d.ReactToMouse;
            _away.IsChecked = d.NoticeAway;
            _water.IsChecked = d.WaterOn;
            int wi = Array.IndexOf(WaterChoices, d.WaterMinutes);
            _waterMinutes.SelectedIndex = wi >= 0 ? wi : 2;
            _stretch.IsChecked = d.StretchOn;
            int si = Array.IndexOf(StretchChoices, d.StretchMinutes);
            _stretchMinutes.SelectedIndex = si >= 0 ? si : 2;
            _focus.Content = _app.Animator.Focusing ? "Parar o foco" : "Começar foco (25 min)";
            _mood.Text = $"Humor de hoje: {_app.Animator.Mood.Title()}";
            var next = Companion.Next(d.Friendship);
            _friendship.Text = next is { } n
                ? $"Amizade: {d.Friendship} ♥ · próximo presente: {n.Item.Title()} em {n.Missing}"
                : $"Amizade: {d.Friendship} ♥ · ganhou todos os presentes!";
            _accessory.Items.Clear();
            _accessory.Items.Add(Accessory.None.Title());
            foreach (var item in Companion.Unlocked(d.Friendship)) _accessory.Items.Add(item.Title());
            _accessory.SelectedIndex = Math.Max(0, Companion.Unlocked(d.Friendship).ToList().IndexOf(_app.Animator.Wearing) + 1);
            _size.SelectedIndex = (int)_app.Settings.Size;
            _play.SelectedIndex = 0;
            _loading = false;
            RefreshEnabled();
        }

        private void RefreshEnabled()
        {
            bool on = _master.IsChecked == true;
            foreach (var c in new Control[] { _walking, _attention, _schedule, _mouse, _away, _water, _waterMinutes,
                                              _stretch, _stretchMinutes, _focus, _play })
                c.IsEnabled = on;
        }

        private void OptionsChanged()
        {
            if (_loading) return;
            var d = _app.Settings.Data;
            bool wasOn = d.AnimationsOn;
            d.AnimationsOn = _master.IsChecked == true;
            d.WalkingOn = _walking.IsChecked == true;
            d.AttentionOn = _attention.IsChecked == true;
            d.ScheduleOn = _schedule.IsChecked == true;
            d.ReactToMouse = _mouse.IsChecked == true;
            d.NoticeAway = _away.IsChecked == true;
            d.WaterOn = _water.IsChecked == true;
            if (_waterMinutes.SelectedIndex >= 0) d.WaterMinutes = WaterChoices[_waterMinutes.SelectedIndex];
            d.StretchOn = _stretch.IsChecked == true;
            if (_stretchMinutes.SelectedIndex >= 0) d.StretchMinutes = StretchChoices[_stretchMinutes.SelectedIndex];
            _app.Settings.Save();
            RefreshEnabled();
            if (wasOn != d.AnimationsOn) _app.ApplyAnimationSettings();
        }

        /// <summary>Escolhe qual presente ela usa (só os já ganhos aparecem na lista).</summary>
        private void AccessoryChanged()
        {
            if (_loading || _accessory.SelectedIndex < 0) return;
            var d = _app.Settings.Data;
            var unlocked = Companion.Unlocked(d.Friendship).ToList();
            d.Accessory = _accessory.SelectedIndex == 0 ? 0 : (int)unlocked[_accessory.SelectedIndex - 1];
            _app.Settings.Save();
        }

        private void SizeChanged()
        {
            if (_loading || _size.SelectedIndex < 0) return;
            _app.Settings.Data.Size = _size.SelectedIndex;
            _app.Settings.Save();
            _app.ApplySize();
        }

        private void PlayChosen()
        {
            if (_loading || _play.SelectedIndex <= 0) return;
            var activity = Playable[_play.SelectedIndex - 1].Activity;
            _loading = true;
            _play.SelectedIndex = 0;
            _loading = false;
            Close();
            _app.PlayNow(activity);
        }
    }
}
