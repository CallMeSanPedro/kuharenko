using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Store.ViewModels.Main;

namespace Store.Views.Main
{
    public partial class TechReservAllView
    {
        private bool _isSyncingSelection;
        private int _syncAttempts;
        private TechReservAllViewModel _subscribedVm;

        public TechReservAllView()
        {
            InitializeComponent();
            Loaded += TechReservAllView_Loaded;
            Unloaded += TechReservAllView_Unloaded;
            DataContextChanged += TechReservAllView_DataContextChanged;
            IsVisibleChanged += TechReservAllView_IsVisibleChanged;
        }

        private void TechReservAllView_Loaded(object sender, RoutedEventArgs e)
        {
            AttachViewModel(DataContext as TechReservAllViewModel);
            SyncSelectedWorkspace(force: true);
        }

        private void TechReservAllView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (IsLoaded && IsVisible)
                SyncSelectedWorkspace(force: true);
        }

        private void TechReservAllView_Unloaded(object sender, RoutedEventArgs e)
        {
            AttachViewModel(null);
        }

        private void TechReservAllView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            AttachViewModel(e.NewValue as TechReservAllViewModel);
            SyncSelectedWorkspace(IsLoaded);
        }

        private void AttachViewModel(TechReservAllViewModel vm)
        {
            if (ReferenceEquals(_subscribedVm, vm))
                return;

            if (_subscribedVm != null)
                _subscribedVm.PropertyChanged -= ViewModel_PropertyChanged;

            _subscribedVm = vm;

            if (_subscribedVm != null)
                _subscribedVm.PropertyChanged += ViewModel_PropertyChanged;
        }

        private void ViewModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TechReservAllViewModel.SelectedWorkspaceIndex))
                SyncSelectedWorkspace();
        }

        private void SyncSelectedWorkspace(bool force = false)
        {
            if (!(DataContext is TechReservAllViewModel vm) || SubTabs == null)
                return;

            _syncAttempts = 0;
            Dispatcher.BeginInvoke(new Action(() => ApplySelectedWorkspace(vm, force)), DispatcherPriority.Loaded);
        }

        private void ApplySelectedWorkspace(TechReservAllViewModel vm, bool force)
        {
            if (!ReferenceEquals(DataContext, vm) || SubTabs == null)
                return;

            if (SubTabs.Items.Count == 0)
            {
                if (_syncAttempts++ < 8)
                    Dispatcher.BeginInvoke(new Action(() => ApplySelectedWorkspace(vm, force)), DispatcherPriority.ContextIdle);
                return;
            }

            var targetIndex = Math.Max(0, Math.Min(vm.SelectedWorkspaceIndex, SubTabs.Items.Count - 1));
            if (!force && SubTabs.SelectedIndex == targetIndex)
            {
                _syncAttempts = 0;
                return;
            }

            _isSyncingSelection = true;
            try
            {
                if (SubTabs.SelectedIndex == targetIndex)
                    SubTabs.SelectedIndex = -1;

                SubTabs.SelectedIndex = targetIndex;
                SubTabs.UpdateLayout();
            }
            finally
            {
                _isSyncingSelection = false;
            }

            if (_syncAttempts >= 8 || SubTabs.SelectedIndex == targetIndex)
                return;

            _syncAttempts++;
            Dispatcher.BeginInvoke(new Action(() => ApplySelectedWorkspace(vm, force)), DispatcherPriority.ContextIdle);
        }

        private void SubTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncingSelection || !ReferenceEquals(e.OriginalSource, SubTabs) || !SubTabs.IsLoaded)
                return;

            if (!(DataContext is TechReservAllViewModel vm) || SubTabs.Items.Count == 0)
                return;

            if (SubTabs.SelectedIndex == vm.SelectedWorkspaceIndex)
            {
                _syncAttempts = 0;
                return;
            }

            if (_syncAttempts >= 8)
                return;

            _syncAttempts++;
            ApplySelectedWorkspace(vm, force: true);
        }
    }
}
