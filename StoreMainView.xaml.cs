using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Store.ViewModels.Main;

namespace Store.Views.Main
{
	public partial class StoreMainView
	{
        private bool _isSyncingSelection;
        private bool _needsVisualRestore;
        private int _syncAttempts;
        private bool _suppressSectionPopupToggle;
        private Popup _openSectionPopup;
        private Window _popupWindow;
        private StoreMainViewModel _subscribedVm;

		public StoreMainView()
		{
			InitializeComponent();
            Loaded += StoreMainView_Loaded;
            Unloaded += StoreMainView_Unloaded;
            DataContextChanged += StoreMainView_DataContextChanged;
            IsVisibleChanged += StoreMainView_IsVisibleChanged;
		}

        private void StoreMainView_Loaded(object sender, RoutedEventArgs e)
        {
            AttachViewModel(DataContext as StoreMainViewModel);
            if (_needsVisualRestore)
                RestoreVisibleTabs();
            else
                SyncSelectedWorkspace();
        }

        private void StoreMainView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (!IsVisible)
            {
                _needsVisualRestore = true;
                return;
            }

            if (IsLoaded && _needsVisualRestore)
                RestoreVisibleTabs();
        }

        private void RestoreVisibleTabs()
        {
            _needsVisualRestore = false;

            if (_openSectionPopup != null)
                _openSectionPopup.IsOpen = false;

            try
            {
                if (BreadcrumbSections != null && BreadcrumbSections.Items.Count > 0)
                    BreadcrumbSections.Items.Refresh();
            }
            catch (InvalidOperationException)
            {
            }

            SyncSelectedWorkspace(force: true);
            LayoutRoot?.InvalidateMeasure();
            LayoutRoot?.UpdateLayout();
        }

        private void StoreMainView_Unloaded(object sender, RoutedEventArgs e)
        {
            _needsVisualRestore = true;
            AttachViewModel(null);
            DetachPopupWindow();
        }

        private void StoreMainView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            AttachViewModel(e.NewValue as StoreMainViewModel);
            SyncSelectedWorkspace(IsLoaded);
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

        private void SyncSelectedWorkspace(bool force = false)
        {
            if (!(DataContext is StoreMainViewModel vm) || MainTabs == null)
                return;

            _syncAttempts = 0;
            Dispatcher.BeginInvoke(new Action(() => ApplySelectedWorkspace(vm, force)), DispatcherPriority.Loaded);
        }

        private void ApplySelectedWorkspace(StoreMainViewModel vm, bool force)
        {
            if (!ReferenceEquals(DataContext, vm) || MainTabs == null)
                return;

            if (force)
                RebuildTabHost(MainTabs);

            if (MainTabs.Items.Count == 0)
            {
                if (_syncAttempts++ < 8)
                    Dispatcher.BeginInvoke(new Action(() => ApplySelectedWorkspace(vm, force)), DispatcherPriority.ContextIdle);
                return;
            }

            var targetIndex = Math.Max(0, Math.Min(vm.SelectedWorkspaceIndex, MainTabs.Items.Count - 1));
            if (!force && MainTabs.SelectedIndex == targetIndex)
            {
                _syncAttempts = 0;
                return;
            }

            _isSyncingSelection = true;
            try
            {
                if (MainTabs.SelectedIndex == targetIndex)
                    MainTabs.SelectedIndex = -1;

                MainTabs.SelectedIndex = targetIndex;
                MainTabs.UpdateLayout();
                ReattachSelectedContent(MainTabs);
            }
            finally
            {
                _isSyncingSelection = false;
            }

            if (_syncAttempts >= 8 || MainTabs.SelectedIndex == targetIndex)
                return;

            _syncAttempts++;
            Dispatcher.BeginInvoke(new Action(() => ApplySelectedWorkspace(vm, force)), DispatcherPriority.ContextIdle);
        }

        private void MainTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncingSelection || !ReferenceEquals(e.OriginalSource, MainTabs) || !MainTabs.IsLoaded)
                return;

            if (!(DataContext is StoreMainViewModel vm) || MainTabs.Items.Count == 0)
                return;

            if (MainTabs.SelectedIndex == vm.SelectedWorkspaceIndex)
            {
                _syncAttempts = 0;
                return;
            }

            if (_syncAttempts >= 8)
                return;

            _syncAttempts++;
            ApplySelectedWorkspace(vm, force: true);
        }

        private void BreadcrumbSection_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var main = DataContext as StoreMainViewModel;
            if (main != null && button?.DataContext != null)
                main.SelectWorkspaceCommand.Execute(button.DataContext);

            OpenTechReservPopup(button);
        }

        private void BreadcrumbCrumb_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            OpenTechReservPopup(sender as DependencyObject);
            e.Handled = true;
        }

        private void OpenTechReservPopup(DependencyObject source)
        {
            var host = source as FrameworkElement;
            if (!(host?.DataContext is TechReservAllViewModel) && FindTechReserv(host) == null)
                return;

            if (_suppressSectionPopupToggle)
                return;

            var popup = FindSectionPopup(source);
            if (popup == null)
                return;

            if (popup.IsOpen)
            {
                popup.IsOpen = false;
                return;
            }

            var placement = FindPlacementTarget(source) ?? host;
            popup.PlacementTarget = placement;
            popup.DataContext = placement.DataContext ?? host.DataContext;
            _openSectionPopup = popup;

            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_suppressSectionPopupToggle || !placement.IsLoaded || popup.IsOpen)
                    return;

                popup.DataContext = placement.DataContext ?? host.DataContext;
                _openSectionPopup = popup;
                popup.IsOpen = true;
            }), DispatcherPriority.Background);
        }

        private void SubSectionPopup_Opened(object sender, EventArgs e)
        {
            var popup = sender as Popup;
            _openSectionPopup = popup;
            var target = popup?.PlacementTarget as FrameworkElement;
            if (popup != null && target != null)
                popup.DataContext = target.DataContext;

            var window = Window.GetWindow(this);
            if (window == null || ReferenceEquals(_popupWindow, window))
                return;

            DetachPopupWindow();
            _popupWindow = window;
            _popupWindow.PreviewMouseDown += Window_PreviewMouseDown_ClosePopup;
        }

        private void SubSectionPopup_Closed(object sender, EventArgs e)
        {
            if (ReferenceEquals(_openSectionPopup, sender))
                _openSectionPopup = null;

            _suppressSectionPopupToggle = true;
            Dispatcher.BeginInvoke(new Action(() => _suppressSectionPopupToggle = false), DispatcherPriority.Input);
        }

        private void Window_PreviewMouseDown_ClosePopup(object sender, MouseButtonEventArgs e)
        {
            var popup = _openSectionPopup;
            if (popup == null || !popup.IsOpen)
                return;

            var source = e.OriginalSource as DependencyObject;
            if (IsDescendant(popup.Child as DependencyObject, source))
                return;
            if (IsDescendant(popup.PlacementTarget as DependencyObject, source))
                return;

            popup.IsOpen = false;
        }

        private void BreadcrumbSubList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var list = sender as ListBox;
            if (list == null)
                return;

            var container = FindListBoxItem(e.OriginalSource as DependencyObject);
            if (container == null)
                return;

            var tech = list.DataContext as TechReservAllViewModel ?? FindTechReserv(list);
            if (tech == null)
                return;

            var workspace = container.DataContext;
            var index = list.ItemContainerGenerator.IndexFromContainer(container);
            if (index < 0 && workspace != null && tech.Workspaces != null)
                index = tech.Workspaces.Cast<object>().ToList().IndexOf(workspace);

            if (index < 0)
                return;

            tech.ActivateSubWorkspace(index);

            var main = DataContext as StoreMainViewModel;
            if (main != null)
                main.SelectWorkspaceCommand.Execute(tech);

            if (_openSectionPopup != null)
                _openSectionPopup.IsOpen = false;

            e.Handled = true;
        }

        private void DetachPopupWindow()
        {
            if (_popupWindow == null)
                return;

            _popupWindow.PreviewMouseDown -= Window_PreviewMouseDown_ClosePopup;
            _popupWindow = null;
        }

        private static ListBoxItem FindListBoxItem(DependencyObject source)
        {
            while (source != null && !(source is ListBoxItem))
                source = VisualTreeHelper.GetParent(source) ?? LogicalTreeHelper.GetParent(source);

            return source as ListBoxItem;
        }

        private static TechReservAllViewModel FindTechReserv(DependencyObject source)
        {
            while (source != null)
            {
                var fe = source as FrameworkElement;
                if (fe?.DataContext is TechReservAllViewModel tech)
                    return tech;

                source = VisualTreeHelper.GetParent(source) ?? LogicalTreeHelper.GetParent(source);
            }

            return null;
        }

        private static FrameworkElement FindPlacementTarget(DependencyObject source)
        {
            var popup = FindSectionPopup(source);
            var grid = popup == null ? null : VisualTreeHelper.GetParent(popup) as Grid;
            if (grid == null)
                return source as FrameworkElement;

            foreach (var child in grid.Children)
            {
                if (child is Button button)
                    return button;
            }

            return source as FrameworkElement;
        }

        private static Popup FindSectionPopup(DependencyObject source)
        {
            var current = source;
            while (current != null)
            {
                var popup = FindPopupChild(current);
                if (popup != null)
                    return popup;

                current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
            }

            return null;
        }

        private static Popup FindPopupChild(DependencyObject node)
        {
            var grid = node as Grid;
            if (grid != null)
            {
                foreach (var child in grid.Children)
                {
                    if (child is Popup popup)
                        return popup;
                }
            }

            var panel = node as Panel;
            if (panel == null)
                return null;

            foreach (UIElement child in panel.Children)
            {
                if (child is Popup popup)
                    return popup;

                var nested = FindPopupChild(child);
                if (nested != null)
                    return nested;
            }

            return null;
        }

        private static void RebuildTabHost(TabControl tabs)
        {
            if (tabs == null)
                return;

            var template = tabs.Template;
            if (template != null)
            {
                tabs.Template = null;
                tabs.Template = template;
                tabs.ApplyTemplate();
            }

            var itemsBinding = BindingOperations.GetBinding(tabs, ItemsControl.ItemsSourceProperty);
            if (itemsBinding != null)
                BindingOperations.SetBinding(tabs, ItemsControl.ItemsSourceProperty, itemsBinding);

            try
            {
                if (tabs.Items.Count > 0)
                    tabs.Items.Refresh();
            }
            catch (InvalidOperationException)
            {
            }

            tabs.UpdateLayout();
        }

        private static void ReattachSelectedContent(TabControl tabs)
        {
            var content = tabs.SelectedContent as UIElement;
            if (content == null || VisualTreeHelper.GetParent(content) != null)
                return;

            var presenter = FindSelectedContentPresenter(tabs);
            if (presenter == null)
                return;

            try
            {
                presenter.Content = null;
                presenter.Content = content;
            }
            catch (InvalidOperationException)
            {
            }
        }

        private static ContentPresenter FindSelectedContentPresenter(DependencyObject node)
        {
            if (node == null)
                return null;

            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(node, i);
                var presenter = child as ContentPresenter;
                if (presenter != null && presenter.Name == "PART_SelectedContentHost")
                    return presenter;

                var nested = FindSelectedContentPresenter(child);
                if (nested != null)
                    return nested;
            }

            return null;
        }

        private static bool IsDescendant(DependencyObject root, DependencyObject node)
        {
            if (root == null || node == null)
                return false;

            while (node != null)
            {
                if (ReferenceEquals(node, root))
                    return true;

                node = VisualTreeHelper.GetParent(node) ?? LogicalTreeHelper.GetParent(node);
            }

            return false;
        }
	}
}
