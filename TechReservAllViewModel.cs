using System;
using System.Linq;
using DatumNode.ViewModels;
using Store.Components.ViewModels;
using Store.ViewModels.Components;
using Store.ViewModels.Consumable;
using Store.ViewModels.Device;
using Store.ViewModels.Device.TechnoReserv;
using Store.ViewModels.Stuff;
using Store.ViewModels.Localization;

namespace Store.ViewModels.Main
{
    public class TechReservAllViewModel : WorkspaceViewModel	
    {
        private static Type _lastSelectedSubSectionType;
        private int _selectedWorkspaceIndex;
        private bool _isRestoringSelection;

        public TechReservViewModel TechReservViewModel { get; set; }
        public ConsumablesTechReservViewModel ConsumablesTechReservViewModel { get; set; }
        public ComponentsTechReservViewModel ComponentsTechReservViewModel { get; set; }
        public StoreDeviceDocViewModel StoreDeviceDocViewModel { get; set; }

        public InventoryViewModel InventoryViewModel { get; set; }
        public StoreStuffMainViewModel StoreStuffMainViewModel { get; set; }
        public StoreDeviceTechReservWorkspaceViewModel StoreDeviceTechReservWorkspaceViewModel { get; set; }

        public bool StoreOrdersPrivileges;
        public bool StuffPrivileges;

        public int SelectedWorkspaceIndex
        {
            get => _selectedWorkspaceIndex;
            set
            {
                if (value < 0 || _selectedWorkspaceIndex == value)
                    return;

                _selectedWorkspaceIndex = value;
                NotifyPropertyChanged("SelectedWorkspaceIndex");
                NotifyPropertyChanged("SelectedWorkspace");

                if (!_isRestoringSelection && value >= 0 && Workspaces != null)
                {
                    var ws = Workspaces.Cast<object>().ElementAtOrDefault(value);
                    if (ws != null)
                        _lastSelectedSubSectionType = ws.GetType();
                }
            }
        }

        public void RestoreLastSubSectionSelection()
        {
            if (Workspaces == null)
                return;

            var list = Workspaces.Cast<object>().ToList();
            if (list.Count == 0)
                return;

            var targetIndex = 0;
            if (_lastSelectedSubSectionType != null)
            {
                var foundIndex = list.FindIndex(w => w != null && w.GetType() == _lastSelectedSubSectionType);
                if (foundIndex >= 0)
                    targetIndex = foundIndex;
            }

            _isRestoringSelection = true;
            try
            {
                _selectedWorkspaceIndex = targetIndex;
                NotifyPropertyChanged("SelectedWorkspaceIndex");
                NotifyPropertyChanged("SelectedWorkspace");
            }
            finally
            {
                _isRestoringSelection = false;
            }
        }

        public TechReservAllViewModel()
        {
            LocalizedTitle.Set(this, "Title_SkladskieOstatki", "Складские остатки");
            // StoreOrdersPrivileges = MainViewModel /*Base*/.Current.CheckPriveleges("Other.StoreOrdersVisibility");
            StuffPrivileges = MainViewModel /*Base*/.Current.CheckPriveleges("Other.PropertyVisibility");

            AddWorkspace(new StoreDeviceTechReservWorkspaceViewModel(), () => StoreDeviceTechReservWorkspaceViewModel);
            AddWorkspace(new ConsumablesTechReservViewModel(), () => ConsumablesTechReservViewModel);
            if (StoreOrdersPrivileges)
            {
                AddWorkspace(new ComponentsTechReservViewModel(), () => ComponentsTechReservViewModel);
            }
          //  AddWorkspace(new InventoryViewModel(), () => InventoryViewModel);

            if (StuffPrivileges)
            {
                AddWorkspace(new StoreStuffMainViewModel(), () => StoreStuffMainViewModel);
            }

            RestoreLastSubSectionSelection();
        }

        public object SelectedWorkspace
        {
            get
            {
                if (Workspaces == null || _selectedWorkspaceIndex < 0)
                    return null;

                return Workspaces.Cast<object>().ElementAtOrDefault(_selectedWorkspaceIndex);
            }
        }

        public void SelectSubWorkspace(object workspace)
        {
            if (workspace == null || Workspaces == null)
                return;

            ActivateSubWorkspace(Workspaces.Cast<object>().ToList().IndexOf(workspace));
        }

        public void ActivateSubWorkspace(int index)
        {
            if (Workspaces == null || index < 0)
                return;

            if (index >= Workspaces.Cast<object>().Count())
                return;

            if (_selectedWorkspaceIndex == index)
            {
                NotifyPropertyChanged("SelectedWorkspaceIndex");
                NotifyPropertyChanged("SelectedWorkspace");
                return;
            }

            SelectedWorkspaceIndex = index;
        }
    }
}
