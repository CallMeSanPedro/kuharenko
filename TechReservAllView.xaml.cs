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
        private TechReservAllViewModel _subscribedVm;

        public TechReservAllView()
        {
            InitializeComponent();
            Loaded += TechReservAllView_Loaded;
            Unloaded += TechReservAllView_Unloaded;
            DataContextChanged += TechReservAllView_DataContextChanged;
        }

        private void TechReservAllView_Loaded(object sender, RoutedEventArgs e)
        {
            AttachViewModel(DataContext as TechReservAllViewModel);
            SyncSelectedWorkspace();
        }

        private void TechReservAllView_Unloaded(object sender, RoutedEventArgs e)
        {
            AttachViewModel(null);
        }

        private void TechReservAllView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            AttachViewModel(e.NewValue as TechReservAllViewModel);
            SyncSelectedWorkspace();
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

        private void SyncSelectedWorkspace()
        {
            if (!(DataContext is TechReservAllViewModel vm) || SubTabs == null)
                return;

            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (SubTabs == null || SubTabs.Items.Count == 0)
                    return;

                var targetIndex = Math.Max(0, Math.Min(vm.SelectedWorkspaceIndex, SubTabs.Items.Count - 1));
                if (SubTabs.SelectedIndex != targetIndex)
                {
                    _isSyncingSelection = true;
                    try
                    {
                        SubTabs.SelectedIndex = targetIndex;
                    }
                    finally
                    {
                        _isSyncingSelection = false;
                    }
                }
            }), DispatcherPriority.Loaded);
        }

        private void SubTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncingSelection || !ReferenceEquals(e.OriginalSource, SubTabs) || !SubTabs.IsLoaded)
                return;

            if (DataContext is TechReservAllViewModel vm && SubTabs.SelectedIndex >= 0)
                vm.SelectedWorkspaceIndex = SubTabs.SelectedIndex;
        }
    }
}
