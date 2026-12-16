using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Store.ViewModels.Main;

namespace Store.Views.Main
{
    public partial class StoreMainView
    {
        private Window _popupWindow;
        private DependencyObject _popupTriggerContainer;

        public StoreMainView()
        {
            InitializeComponent();
            Unloaded += StoreMainView_Unloaded;
            IsVisibleChanged += StoreMainView_IsVisibleChanged;
        }

        private void StoreMainView_Unloaded(object sender, RoutedEventArgs e)
        {
            ClosePopup();
            DetachPopupWindow();
        }

        private void StoreMainView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (!IsVisible)
                ClosePopup();
        }

        private void BreadcrumbSection_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null)
                return;

            var tech = button.DataContext as TechReservAllViewModel;
            if (tech == null)
            {
                ClosePopup();
                return;
            }

            ToggleTechReservPopup(button, tech);
        }

        private void BreadcrumbCrumb_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var element = sender as FrameworkElement;
            var tech = element?.DataContext as TechReservAllViewModel;
            if (tech == null)
                return;

            var placement = FindSectionButton(element) ?? element;
            ToggleTechReservPopup(placement, tech);
            e.Handled = true;
        }

        private void ToggleTechReservPopup(FrameworkElement placement, TechReservAllViewModel tech)
        {
            if (TechReservPopup == null || placement == null || tech == null)
                return;

            if (TechReservPopup.IsOpen)
            {
                ClosePopup();
                return;
            }

            _popupTriggerContainer = VisualTreeHelper.GetParent(placement);
            TechReservPopup.PlacementTarget = placement;
            TechReservPopup.DataContext = tech;
            TechReservPopup.IsOpen = true;
        }

        private void ClosePopup()
        {
            _popupTriggerContainer = null;
            if (TechReservPopup == null)
                return;

            TechReservPopup.IsOpen = false;
            TechReservPopup.DataContext = null;
        }

        private void TechReservPopup_Opened(object sender, EventArgs e)
        {
            var window = Window.GetWindow(this);
            if (window == null || ReferenceEquals(_popupWindow, window))
                return;

            DetachPopupWindow();
            _popupWindow = window;
            _popupWindow.PreviewMouseDown += Window_PreviewMouseDown_ClosePopup;
            _popupWindow.Deactivated += Window_Deactivated_ClosePopup;
        }

        private void TechReservPopup_Closed(object sender, EventArgs e)
        {
            DetachPopupWindow();
        }

        private void Window_Deactivated_ClosePopup(object sender, EventArgs e)
        {
            ClosePopup();
        }

        private void Window_PreviewMouseDown_ClosePopup(object sender, MouseButtonEventArgs e)
        {
            if (TechReservPopup == null || !TechReservPopup.IsOpen)
                return;

            var source = e.OriginalSource as DependencyObject;
            if (IsDescendant(TechReservPopup.Child, source))
                return;
            if (IsDescendant(_popupTriggerContainer ?? TechReservPopup.PlacementTarget, source))
                return;

            ClosePopup();
        }

        private void BreadcrumbSubList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var list = sender as ListBox;
            if (list == null)
                return;

            var container = FindListBoxItem(e.OriginalSource as DependencyObject);
            if (container == null)
                return;

            var tech = list.DataContext as TechReservAllViewModel;
            if (tech == null)
                return;

            var index = list.ItemContainerGenerator.IndexFromContainer(container);
            if (index < 0 && container.DataContext != null && tech.Workspaces != null)
                index = tech.Workspaces.Cast<object>().ToList().IndexOf(container.DataContext);

            if (index < 0)
                return;

            tech.ActivateSubWorkspace(index);

            var main = DataContext as StoreMainViewModel;
            if (main != null)
                main.SelectWorkspaceCommand.Execute(tech);

            ClosePopup();
            e.Handled = true;
        }

        private void DetachPopupWindow()
        {
            if (_popupWindow == null)
                return;

            _popupWindow.PreviewMouseDown -= Window_PreviewMouseDown_ClosePopup;
            _popupWindow.Deactivated -= Window_Deactivated_ClosePopup;
            _popupWindow = null;
        }

        private static ListBoxItem FindListBoxItem(DependencyObject source)
        {
            while (source != null && !(source is ListBoxItem))
                source = VisualTreeHelper.GetParent(source) ?? LogicalTreeHelper.GetParent(source);

            return source as ListBoxItem;
        }

        private static FrameworkElement FindSectionButton(DependencyObject source)
        {
            var current = source;
            while (current != null)
            {
                var panel = current as StackPanel;
                if (panel != null)
                {
                    foreach (UIElement child in panel.Children)
                    {
                        if (child is Button button)
                            return button;
                    }
                }

                current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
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
