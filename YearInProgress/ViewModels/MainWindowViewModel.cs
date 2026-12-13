using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using neXn.Ui.Avalonia.ViewModels;
using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using YearInProgress.Logic;
using YearInProgress.ViewElements;
using YearInProgress.Views;

namespace YearInProgress.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        private readonly Grid _workingGrid = null;
        private readonly ProgressBoxAdvanced[,] _progressBoxesAdvanced = new ProgressBoxAdvanced[10, 10];
        private readonly DispatcherTimer _reinitTimer = new();
        private bool _isFirstRun = true;
        private int _lastRunDay = 0;
        private int _refreshRetirementStringInSecondsLeft;
        private string _currentRetirementString = null;

        #region BindableProperties
        [ObservableProperty]
        public partial string VersionInfo { get; set; } = null;

        [ObservableProperty]
        public partial string Text { get; set; }

        [ObservableProperty]
        public partial string CurrentDate { get; set; } = "July, 1 1987";

        [ObservableProperty]
        public partial string CurrentTimeString { get; set; } = "07:56:24";

        [ObservableProperty]
        public partial string RetirementString { get; set; } = "88 days, 50 min, 24 sec";

        [ObservableProperty]
        public partial bool DisplayClock { get; set; }
        partial void OnDisplayClockChanged(bool value)
        {
            if (!Design.IsDesignMode && !_isFirstRun)
            {
                Task.Run(async () => await this.SaveSettingsToConfig());
            }
        }

        [ObservableProperty]
        public partial bool DisplayDate { get; set; }
        partial void OnDisplayDateChanged(bool value)
        {
            if (!Design.IsDesignMode && !_isFirstRun)
            {
                Task.Run(async () => await this.SaveSettingsToConfig());
            }
        }

        [ObservableProperty]
        public partial bool DisplayRetirement { get; set; }
        partial void OnDisplayRetirementChanged(bool value)
        {
            if (!Design.IsDesignMode && !_isFirstRun)
            {
                Task.Run(async () => await this.SaveSettingsToConfig());
            }
        }

        [ObservableProperty]
        public partial bool CompactView { get; set; }
        partial void OnCompactViewChanged(bool value)
        {
            if (!Design.IsDesignMode && !_isFirstRun)
            {
                Task.Run(async () => await this.SaveSettingsToConfig());
                this.ReInitialize();
            }
        }

        [ObservableProperty]
        public partial DateTime SetBirthday { get; set; }

        [ObservableProperty]
        public partial bool TopMost { get; set; }
        partial void OnTopMostChanged(bool value)
        {
            if (!Design.IsDesignMode && !_isFirstRun)
            {
                Task.Run(async () => await this.SaveSettingsToConfig());
            }
        }

        [ObservableProperty]
        public partial bool IsAutostart { get; set; }
        partial void OnIsAutostartChanged(bool value)
        {
            if (Design.IsDesignMode)
            {
                return;
            }

            if (this._isFirstRun)
            {
                return;
            }

            if (OperatingSystem.IsWindows())
            {
                AutoStartManager.ToggleAutoStart();
                this.IsAutostart = AutoStartManager.IsAutostartEnabled();
            }
        }

        [ObservableProperty]
        public partial bool EnabledAutostartMenuItem { get; set; } = OperatingSystem.IsWindows();

        [ObservableProperty]
        public partial bool IsNewVersionMenuItemVisible { get; set; }

        [ObservableProperty]
        public partial Version LatestOnlineVersion { get; set; }
        #endregion

        private static TimeSpan GetTimeUntilNextSecond()
        {
            return TimeSpan.FromMilliseconds(1000 - DateTime.Now.Millisecond);
        }

        private void ApplyValuesFromUserConfig()
        {
            _refreshRetirementStringInSecondsLeft = Globals.Configuration.RuntimeConfiguration.RefreshrateOfRandomRetirementString;
            this.SetBirthday = Globals.Configuration.RuntimeConfiguration.Birthday;
            this.TopMost = Globals.Configuration.RuntimeConfiguration.TopMost;
            this.CompactView = Globals.Configuration.RuntimeConfiguration.CompactView;
            this.DisplayRetirement = Globals.Configuration.RuntimeConfiguration.DisplayRetirement;
            this.DisplayDate = Globals.Configuration.RuntimeConfiguration.DisplayDate;
            this.DisplayClock = Globals.Configuration.RuntimeConfiguration.DisplayClock;
        }

        /// <summary>
        /// Initializes and calculate
        /// </summary>
        private void Initialize()
        {
            this.DisplayClock = Globals.Configuration.RuntimeConfiguration.DisplayClock;
            this.DisplayDate = Globals.Configuration.RuntimeConfiguration.DisplayDate;
            this.DisplayRetirement = Globals.Configuration.RuntimeConfiguration.DisplayRetirement;

            this.CreateGridAdvanced();

            int daycountOftheYear = DateTime.IsLeapYear(DateTime.Now.Year) ? 366 : 365;
#pragma warning disable S6561
            int daysPassed = (DateTime.Now - new DateTime(DateTime.Now.Year, 1, 1, 0, 0, 0, DateTimeKind.Local)).Days;
#pragma warning restore S6561
            float percentagePassed = (daysPassed * 100f) / daycountOftheYear;

            this.Text = $"{DateTime.Now.Year} is {Math.Round(percentagePassed, 2)}% complete";
            this.CurrentDate = DateTime.Now.ToString("MMMM dd, yyyy", CultureInfo.InvariantCulture);

            float markedDays = percentagePassed;

            int currentIteration = 0;
            int currentRow = 0;

            foreach (ProgressBoxAdvanced pb in _progressBoxesAdvanced)
            {
                if (markedDays >= 1f)
                {
                    pb.Value = 100d;
                }
                if (markedDays < 1 && markedDays > 0f)
                {
                    pb.Value = markedDays * 100d;
                }
                if (markedDays > 0f)
                {
                    markedDays--;
                }

                if (Globals.Configuration.RuntimeConfiguration.CompactView && pb.Value <= 0 && _progressBoxesAdvanced[currentRow, 0].Value <= 0)
                {
                    continue;
                }

                _workingGrid.Children.Add(pb);

                currentIteration++;

                if (currentIteration % 10 == 0)
                {
                    currentRow++;
                }
            }
        }

        private void InitializeDesign()
        {
            this.CreateGridAdvanced();

            Random rnd = new(BitConverter.ToInt32(Guid.NewGuid().ToByteArray()));
            int filledBoxes = rnd.Next(0, 100);

            this.Text = $"{rnd.Next(2000, 2035)} is {filledBoxes}% complete";
            this.CurrentDate = DateTime.Now.ToString("MMMM dd, yyyy", CultureInfo.InvariantCulture);

            this.DisplayClock = true;
            this.DisplayDate = true;
            this.DisplayRetirement = true;

            bool smallFill = false;

            foreach (ProgressBoxAdvanced pb in _progressBoxesAdvanced)
            {
                pb.Value = filledBoxes > 0 ? 100d : (smallFill ? rnd.NextDouble() * 100d : 0d);
                filledBoxes--;
                smallFill = filledBoxes == 0;

                _workingGrid.Children.Add(pb);
            }

            this.RetirementString = _currentRetirementString.Replace("{Placeholder}", $"99 days,\n23 hrs, 59 mins, 59 sec").Trim('\n');
        }

        #region Ctor
        public MainWindowViewModel() : base(nameof(MainWindowViewModel))
        {
            this.VersionInfo = $"Version: {typeof(MainWindowViewModel).Assembly.GetName().Version}";
            _lastRunDay = DateTime.Now.Day;
            _currentRetirementString = HelperFunctions.LoadRandomMotivationalRetirementText();
        }

        public MainWindowViewModel(Grid workingGrid) : this()
        {
            _workingGrid = workingGrid;

            if (Design.IsDesignMode)
            {
                this.InitializeDesign();
                return;
            }

            this.ApplyValuesFromUserConfig();

            if (OperatingSystem.IsWindows())
            {
                this.IsAutostart = AutoStartManager.IsAutostartEnabled();
            }

            Task.Run(async () =>
            {
                Version v = await UpdateManager.GetLatestVersionAsync();

                if (HelperFunctions._assembly.GetName().Version < v)
                {
                    await Dispatcher.UIThread.InvokeAsync(() =>
                    {
                        this.IsNewVersionMenuItemVisible = true;
                        this.LatestOnlineVersion = v;
                    });
                }

                await Dispatcher.UIThread.InvokeAsync(() => this.IsNewVersionMenuItemVisible = false);
            });

            this.Initialize();

            _reinitTimer.Tick += this.TimerElapsed;
            _reinitTimer.Interval = GetTimeUntilNextSecond();
            _reinitTimer.Start();

        }
        #endregion

        #region Commands
        [RelayCommand]
        private void CheckBoxClick(MenuItem menuItem)
        {
            if (menuItem == null || string.IsNullOrEmpty(menuItem.Tag.ToString()))
            {
                return;
            }

            PropertyInfo prop = typeof(MainWindowViewModel).GetProperties().FirstOrDefault(x => x.Name == menuItem.Tag.ToString());
            prop?.SetValue(this, !(bool)prop.GetValue(this));
        }

        [RelayCommand]
        private static async Task CloseApplication()
        {
            await Globals.Configuration.SaveAsync();

            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.Shutdown();
            }
        }

        [RelayCommand]
        private void OpenOptions()
        {
            Options o = new();
            o.ShowDialog(base.Instance);
        }

        [RelayCommand]
        private void OpenChangelog()
        {
            Changelog c = new();
            c.ShowDialog(base.Instance);
        }

        [RelayCommand]
        private void GetNewMotivation()
        {
            this.ShowRandomRetirementsString(true);
        }

        [RelayCommand]
        private static void OpenGithubPage()
        {
            HelperFunctions.OpenWebsite(Constants.GITHUB_LATEST_RELEASE_URL);
        }
        #endregion

        private void TimerElapsed(object sender, EventArgs e)
        {
            if (this.DisplayClock)
            {
                this.CurrentTimeString = DateTime.Now.ToString("HH:mm:ss");
            }

            if (_lastRunDay != DateTime.Now.Day)
            {
                this.ReInitialize();
                _lastRunDay = DateTime.Now.Day;
            }

            this.ShowRandomRetirementsString();

            _isFirstRun = false;

            _reinitTimer.Interval = GetTimeUntilNextSecond();
        }

        private void ShowRandomRetirementsString(bool force = false)
        {
            if (this.DisplayRetirement && Globals.Configuration.RuntimeConfiguration.Birthday != default)
            {
                TimeSpan substracted = Globals.Configuration.RuntimeConfiguration.Birthday.AddYears(Globals.Configuration.RuntimeConfiguration.RetirementWithYear) - Globals.Configuration.RuntimeConfiguration.Birthday;
#pragma warning disable S6561
                TimeSpan time = substracted - (DateTime.Now - Globals.Configuration.RuntimeConfiguration.Birthday);
#pragma warning restore S6561

                _refreshRetirementStringInSecondsLeft--;

                this.RetirementString = _currentRetirementString.Replace("{Placeholder}", $"{(int)time.TotalDays:N0} days,\n{time.Hours} hrs, {time.Minutes} mins, {time.Seconds} sec").Trim('\n');

                if (force)
                {
                    _refreshRetirementStringInSecondsLeft = 0;
                }

                if (_refreshRetirementStringInSecondsLeft <= 0)
                {
                    _refreshRetirementStringInSecondsLeft = Globals.Configuration.RuntimeConfiguration.RefreshrateOfRandomRetirementString;
                    _currentRetirementString = HelperFunctions.LoadRandomMotivationalRetirementText();
                }
            }
        }

        private async Task SaveSettingsToConfig()
        {
            Globals.Configuration.RuntimeConfiguration.DisplayClock = this.DisplayClock;
            Globals.Configuration.RuntimeConfiguration.DisplayDate = this.DisplayDate;
            Globals.Configuration.RuntimeConfiguration.DisplayRetirement = this.DisplayRetirement;
            Globals.Configuration.RuntimeConfiguration.Birthday = this.SetBirthday;
            Globals.Configuration.RuntimeConfiguration.CompactView = this.CompactView;
            Globals.Configuration.RuntimeConfiguration.TopMost = this.TopMost;

            await Globals.Configuration.SaveAsync();
        }

        private void CreateGridAdvanced()
        {
            _workingGrid.Children.Clear();

            for (int i = 0; i < 10; i++)
            {
                for (int ii = 0; ii < 10; ii++)
                {
                    ProgressBoxAdvanced progressBox = new()
                    {
                        Margin = new(0, 0, 0, 4),
                        [Grid.RowProperty] = i,
                        [Grid.ColumnProperty] = ii,
                        Opacity = 0.8,
                        Tag = $"{i},{ii}"
                    };

                    _progressBoxesAdvanced[i, ii] = progressBox;
                }
            }
        }

        public void ReInitialize()
        {
            _workingGrid.Children.Clear();
            this.Initialize();
        }
    }
}
