using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Store.ViewModels.Main;

namespace Store.Views.Main
{
	public partial class StoreMainView
	{
        private bool _isSyncingSelection;
        private bool _suppressSectionPopupToggle;
        private Popup _openSectionPopup;
        private StoreMainViewModel _subscribedVm;

		public StoreMainView()
		{
			InitializeComponent();
            Loaded += StoreMainView_Loaded;
            Unloaded += StoreMainView_Unloaded;
            DataContextChanged += StoreMainView_DataContextChanged;
		}

        private void StoreMainView_Loaded(object sender, RoutedEventArgs e)
        {
            AttachViewModel(DataContext as StoreMainViewModel);
            SyncSelectedWorkspace();
        }

        private void StoreMainView_Unloaded(object sender, RoutedEventArgs e)
        {
            AttachViewModel(null);
        }

        private void StoreMainView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            AttachViewModel(e.NewValue as StoreMainViewModel);
            SyncSelectedWorkspace();
        }

        private void AttachViewModel(StoreMainViewModel vm)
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
            if (e.PropertyName == nameof(StoreMainViewModel.SelectedWorkspaceIndex))
                SyncSelectedWorkspace();
        }

        private void SyncSelectedWorkspace()
        {
            if (!(DataContext is StoreMainViewModel vm) || MainTabs == null)
                return;

            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (MainTabs == null || MainTabs.Items.Count == 0)
                    return;

                var targetIndex = Math.Max(0, Math.Min(vm.SelectedWorkspaceIndex, MainTabs.Items.Count - 1));
                if (MainTabs.SelectedIndex != targetIndex)
                {
                    _isSyncingSelection = true;
                    try
                    {
                        MainTabs.SelectedIndex = targetIndex;
                    }
                    finally
                    {
                        _isSyncingSelection = false;
                    }
                }
            }), DispatcherPriority.Loaded);
        }

        private void MainTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncingSelection || !ReferenceEquals(e.OriginalSource, MainTabs) || !MainTabs.IsLoaded)
                return;

            if (DataContext is StoreMainViewModel vm && MainTabs.SelectedIndex >= 0)
                vm.SelectedWorkspaceIndex = MainTabs.SelectedIndex;
        }

        private void BreadcrumbSection_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (!(button?.DataContext is TechReservAllViewModel))
                return;

            if (_suppressSectionPopupToggle)
                return;

            var popup = FindSectionPopup(button);
            if (popup == null || popup.IsOpen)
                return;

            popup.PlacementTarget = button;
            _openSectionPopup = popup;
            popup.IsOpen = true;
        }

        private void SubSectionPopup_Closed(object sender, EventArgs e)
        {
            if (ReferenceEquals(_openSectionPopup, sender))
                _openSectionPopup = null;

            _suppressSectionPopupToggle = true;
            Dispatcher.BeginInvoke(new Action(() => _suppressSectionPopupToggle = false), DispatcherPriority.Input);
        }

        private void BreadcrumbSubList_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var list = sender as ListBox;
            if (list == null)
                return;

            var container = ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject) as ListBoxItem;
            if (container == null)
                return;

            var tech = list.DataContext as TechReservAllViewModel;
            if (tech == null)
                return;

            var index = list.ItemContainerGenerator.IndexFromContainer(container);
            if (index < 0)
                return;

            tech.SelectedWorkspaceIndex = index;

            var main = DataContext as StoreMainViewModel;
            if (main != null)
                main.SelectWorkspaceCommand.Execute(tech);

            if (_openSectionPopup != null)
                _openSectionPopup.IsOpen = false;
        }

        private static Popup FindSectionPopup(Button button)
        {
            var grid = VisualTreeHelper.GetParent(button) as Grid;
            if (grid == null)
                return null;

            foreach (var child in grid.Children)
            {
                if (child is Popup popup)
                    return popup;
            }

            return null;
        }
	}
}
