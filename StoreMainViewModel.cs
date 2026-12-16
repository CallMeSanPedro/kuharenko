using System;
using System.Linq;
using System.Windows.Input;
using DatumNode.ViewModels;
using Store.Common;
using Store.Models.Tree;
using Store.ViewModels.Audit;
using Store.ViewModels.Batches;
using Store.ViewModels.Device;
using Store.ViewModels.Orders;
using Store.ViewModels.Reference.Responsibles;
using Store.ViewModels.Stuff;
using Store.ViewModels.Tree;
using Store.ViewModels.Localization;

namespace Store.ViewModels.Main
{
	public class StoreMainViewModel : WorkspaceViewModel	
	{
        private static Type _lastSelectedSectionType;
        private int _selectedWorkspaceIndex;
        private bool _isRestoringSelection;
        private string _currentStoreName;
        private string _currentStoreDopinfo;
        private object _activeSection;
        private ICommand _selectWorkspaceCommand;

        public decimal StoreTypeId { get; set; }
        public bool StuffPrivileges;
        public bool AuditPrivileges;

        public ICommand SelectWorkspaceCommand => _selectWorkspaceCommand ?? (_selectWorkspaceCommand = new DelegateCommand<object>(SelectWorkspace));

        private void SelectWorkspace(object workspace)
        {
            if (workspace == null || Workspaces == null)
                return;

            var idx = Workspaces.Cast<object>().ToList().IndexOf(workspace);
            if (idx < 0)
                return;

            if (_selectedWorkspaceIndex == idx)
                UpdateActiveSection();
            else
                SelectedWorkspaceIndex = idx;
        }

        public string CurrentStoreName
        {
            get => _currentStoreName;
            set
            {
                if (_currentStoreName == value)
                    return;

                _currentStoreName = value;
                NotifyPropertyChanged("CurrentStoreName");
            }
        }

        public string CurrentStoreDopinfo
        {
            get => _currentStoreDopinfo;
            set
            {
                if (_currentStoreDopinfo == value)
                    return;

                _currentStoreDopinfo = value;
                NotifyPropertyChanged("CurrentStoreDopinfo");
            }
        }

        public object ActiveSection
        {
            get => _activeSection;
            private set
            {
                if (ReferenceEquals(_activeSection, value))
                    return;

                _activeSection = value;
                NotifyPropertyChanged("ActiveSection");
                NotifyPropertyChanged("ActiveTechReserv");
                NotifyPropertyChanged("IsTechReservActive");
            }
        }

        public TechReservAllViewModel ActiveTechReserv => ActiveSection as TechReservAllViewModel;
        public bool IsTechReservActive => ActiveSection is TechReservAllViewModel;

        public int SelectedWorkspaceIndex
        {
            get => _selectedWorkspaceIndex;
            set
            {
                if (value < 0 || _selectedWorkspaceIndex == value)
                    return;

                _selectedWorkspaceIndex = value;
                NotifyPropertyChanged("SelectedWorkspaceIndex");
                UpdateActiveSection();

                if (!_isRestoringSelection && ActiveSection != null)
                    _lastSelectedSectionType = ActiveSection.GetType();
            }
        }

        private void UpdateActiveSection()
        {
            ActiveSection = _selectedWorkspaceIndex >= 0 && Workspaces != null
                ? Workspaces.Cast<object>().ElementAtOrDefault(_selectedWorkspaceIndex)
                : null;
        }

        public void RestoreLastSectionSelection()
        {
            if (Workspaces == null)
                return;

            var list = Workspaces.Cast<object>().ToList();
            if (list.Count == 0)
            {
                ActiveSection = null;
                return;
            }

            var targetIndex = 0;
            if (_lastSelectedSectionType != null)
            {
                var foundIndex = list.FindIndex(w => w != null && w.GetType() == _lastSelectedSectionType);
                if (foundIndex >= 0)
                    targetIndex = foundIndex;
            }

            _isRestoringSelection = true;
            try
            {
                _selectedWorkspaceIndex = targetIndex;
                NotifyPropertyChanged("SelectedWorkspaceIndex");
                UpdateActiveSection();
            }
            finally
            {
                _isRestoringSelection = false;
            }
        }

        public StoreMainViewModel()
		{			
			
			LocalizedTitle.Set(this, "Title_Sklad", "Склад");
            
            
			RegisterMaster<IViewModel<StoreTree>>((container, master) =>
			{

			    if (master.CurrentItem != null)
			    {
                    CurrentStoreName = master.CurrentItem.InfouzelSname;
                    CurrentStoreDopinfo = master.CurrentItem.Dopinfo;
                    try
                    {
                        StoreTypeId = Convert.ToDecimal(master.CurrentItem.Dopinfo);
                    }
                    catch (FormatException e)
                    {
                        StoreTypeId = -1;
                    }
			    }

                StuffPrivileges = MainViewModel /*Base*/.Current.CheckPriveleges("Other.PropertyVisibility");
                AuditPrivileges = MainViewModel /*Base*/.Current.CheckPriveleges("Other.AuditVisibility");

                if (StoreTypeId > 0 && StoreTypeId<11)
				{
                    var en = true;

					
                  //Приколы лилит 2026  AddWorkspace(new StoreDeviceDocViewModel(), () => StoreDeviceDocViewModel);


                   //AddWorkspace(new StoreOrdersMainViewModel(), () => StoreOrdersMainViewModel);
					
                    if (StoreTypeId != (int)StoreTypes.Backpack)
                    {
                        en = false;
                    }

                  //  if (StoreTypeId!=(int)StoreTypes.Backpack)
                      //  AddWorkspace(new StoreResponsibleViewModel() { IsEnableForm = en }, () => OwnershipViewModel);

                    //AddWorkspace(new TechReservViewModel(), () => TechReservViewModel);
                    //AddWorkspace(new ConsumablesTechReservViewModel(), () => ConsumablesTechReservViewModel);
                    AddWorkspace(new TechReservAllViewModel(), () => TechReservAllViewModel);
                    AddWorkspace(new StoreDocDeviceViewModel(), () => StoreDocDeviceViewModel);
                    //Приколы лилит 2026 AddWorkspace(new InventoryViewModel(), () => InventoryViewModel);

                    AddWorkspace(new StoreParamWorkSpaceViewModel() { IsEnableForm = en }, () => StoreParamWorkSpaceViewModel);
                    // AddWorkspace(new InventoryListViewModel(), () => InventoryListViewModel);

                    //20260805
                    //  AddWorkspace(new StoreParamChildViewModel(), () => StoreParamViewModel);


                  /* //Приколы лилит 2026   if (StuffPrivileges)
                    {
                        AddWorkspace(new StoreStuffMainViewModel(), () => StoreStuffMainViewModel);
                    }

                  */

                    if (StoreTypeId==(int)StoreTypes.Central || StoreTypeId == (int)StoreTypes.Spares)
                        AddWorkspace(new BatchAttributesMasterDetailViewModel(), () => BatchAttributesMasterDetailViewModel);
                   
				}
				else
				{
                    //AddWorkspace(new StoreDeviceDocViewModel(), () => StoreDeviceDocViewModel);
                    AddWorkspace(new StoreDeviceTechReservWorkspaceViewModel(), () => StoreDeviceTechReservWorkspaceViewModel);
                  //  AddWorkspace(new InventoryListViewModel(), () => InventoryListViewModel);
                    if (StuffPrivileges)
                    {
                        AddWorkspace(new StoreStuffMainViewModel(), () => StoreStuffMainViewModel);
                    }

                  
                    // AddWorkspace(new StuffUpcomingVerificationViewModel(), () => StuffUpcomingVerificationViewModel);

                    //Временно!
                    //AddWorkspace(new StoreDocDeviceViewModel(), () => StoreDocDeviceViewModel);
                }

                RestoreLastSectionSelection();
			});
		    StoreMessages.AddDeviceFromStoreToStoreMain.Register(this, x => StoreDocDeviceViewModel?.DetailViewModel?.Refresh());
			//StoreMessages.AddDeviceFileToStoreMain.Register(this, x =>
			//	((ItemsViewModel<StoreDevice>)(((StoreDocDeviceViewModel)).DetailViewModel)).Items.Add(new StoreDevice())
			//);
		}

		public StoreDocDeviceViewModel StoreDocDeviceViewModel { get; set; }
        public StoreDeviceDocViewModel StoreDeviceDocViewModel { get; set; }
        //для ДНР
        //public StoreOrdersMainViewModel StoreOrdersMainViewModel { get; set; }
        
        //public StoreDeviceInfoViewModel StoreDeviceInfoViewModel { get; set; }
		public StoreResponsibleViewModel OwnershipViewModel { get; set; }
        public StoreParamChildViewModel StoreParamViewModel { get; set; }
        //public TechReservViewModel TechReservViewModel { get; set; }
        //public ConsumablesTechReservViewModel ConsumablesTechReservViewModel { get; set; }
        public TechReservAllViewModel TechReservAllViewModel { get; set; }
        //Для ДНР
        public InventoryListViewModel InventoryListViewModel { get; set; }
        public InventoryViewModel InventoryViewModel { get; set; }
        public BatchAttributesMasterDetailViewModel BatchAttributesMasterDetailViewModel { get; set; }
        public StoreStuffMainViewModel StoreStuffMainViewModel { get; set; }
        public StuffUpcomingVerificationViewModel StuffUpcomingVerificationViewModel { get; set; }
        public StoreParamWorkSpaceViewModel StoreParamWorkSpaceViewModel { get; set; }
        public StoreDeviceTechReservWorkspaceViewModel StoreDeviceTechReservWorkspaceViewModel { get; set; }

    }

}
