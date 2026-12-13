using Avalonia.Controls;
using Avalonia.Threading;
using neXn.Ui.Avalonia;
using System;
using YearInProgress.ViewLogic;
using YearInProgress.ViewModels;

namespace YearInProgress.Views
{
    public partial class Changelog : Window
    {
        private readonly ChangelogViewModel _vm = null;
        private readonly WindowDragHandler _wdh = null;

        #region Ctor
        public Changelog()
        {
            this.InitializeComponent();
            _vm = new()
            {
                Instance = this
            };
            this.DataContext = _vm;

            _wdh = new(this)
            {
                IsEnabled = true
            };
        }
        #endregion

        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e);
            Dispatcher.UIThread.Post(() => this.CenterHorizontallyToOwner(), DispatcherPriority.Background);
        }
    }
}