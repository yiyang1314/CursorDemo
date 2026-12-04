using AyuUI.Controll.Commands;
using AyuUI.Controll.Controls.PackIcon;
using AyuUI.Controll.Dialogs;
using AyuUI.Controll.IOC.Attributes;
using AyuUI.Controll.Toasts;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;

namespace JDCloudChat.ViewModels
{
    public class IconDisplayItem
    {
        public AyuIconKind Kind { get; set; }
        public string Name => Kind.ToString();
        public string Category { get; set; }
        public string XamlSnippet => $"<AyuIcon:AyuIcon Kind=\"{Name}\" Width=\"18\" Height=\"18\" />";
    }
    [Service(ServiceLifetime.Singleton)]
    public class AyuIconExampleViewModel : INotifyPropertyChanged
    {
        private string _searchText = string.Empty;
        private string _selectedCategory = "全部 (120)";
        private string _copiedToastText = string.Empty;
        private bool _isToastVisible;

        public ObservableCollection<IconDisplayItem> AllIcons { get; } = new ObservableCollection<IconDisplayItem>();
        public ICollectionView FilteredIcons { get; }
        public List<string> Categories { get; }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (_searchText != value)
                {
                    _searchText = value;
                    OnPropertyChanged();
                    FilteredIcons.Refresh();
                }
            }
        }

        public string SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (_selectedCategory != value)
                {
                    _selectedCategory = value;
                    OnPropertyChanged();
                    FilteredIcons.Refresh();
                }
            }
        }

        public string CopiedToastText
        {
            get => _copiedToastText;
            set { _copiedToastText = value; OnPropertyChanged(); }
        }

        public bool IsToastVisible
        {
            get => _isToastVisible;
            set { _isToastVisible = value; OnPropertyChanged(); }
        }

        public RelayCommand<IconDisplayItem> CopyIconCommand { get; }

        public AyuIconExampleViewModel()
        {
            Categories = new List<string>
            {
                "全部 (120)",
                "基础按钮与导航",
                "编辑与文本",
                "文件与文档",
                "用户与系统管理",
                "电脑与设备控制"
            };

            LoadAllIcons();

            FilteredIcons = CollectionViewSource.GetDefaultView(AllIcons);
            FilteredIcons.Filter = FilterIconPredicate;

            CopyIconCommand = new RelayCommand<IconDisplayItem>(async param =>
            {
                if (param is IconDisplayItem item)
                {
                    try
                    {
                        Clipboard.SetDataObject(item.XamlSnippet, true);
                        CopiedToastText = $"已复制：{item.XamlSnippet}";
                        AyuToast.Success(CopiedToastText,"复制内容",5, ToastPosition.BottomRight);
                        var box = AyuMessageBox.ShowLoading(CopiedToastText);

                        //IsToastVisible = true;
                        await Task.Delay(2000);
                        box.Close();
                        //IsToastVisible = false;
                    }
                    catch
                    {
                        // 忽略剪贴板瞬时占用
                    }
                }
            });
        }

        private void LoadAllIcons()
        {
            var values = Enum.GetValues(typeof(AyuIconKind)).Cast<AyuIconKind>()
                .Where(k => k != AyuIconKind.None)
                .ToList();

            for (int i = 0; i < values.Count; i++)
            {
                string cat;
                if (i < 30) cat = "基础按钮与导航";
                else if (i < 50) cat = "编辑与文本";
                else if (i < 75) cat = "文件与文档";
                else if (i < 95) cat = "用户与系统管理";
                else cat = "电脑与设备控制";

                AllIcons.Add(new IconDisplayItem
                {
                    Kind = values[i],
                    Category = cat
                });
            }
        }

        private bool FilterIconPredicate(object obj)
        {
            if (!(obj is IconDisplayItem item)) return false;

            if (SelectedCategory != "全部 (120)" && item.Category != SelectedCategory)
                return false;

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                return item.Name.IndexOf(SearchText.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
            }

            return true;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
