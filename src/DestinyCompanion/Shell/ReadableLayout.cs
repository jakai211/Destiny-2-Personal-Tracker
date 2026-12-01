using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DestinyCompanion;

public partial class MainWindow
{
    void SetupReadableLayout()
    {
        foreach (var tab in Tabs.Items.Cast<TabItem>())
        {
            if (tab.Content is DockPanel dock)
            {
                var bottom = dock.Children.OfType<ScrollViewer>().FirstOrDefault(v => DockPanel.GetDock(v) == Dock.Bottom);
                var table = dock.Children.OfType<DataGrid>().FirstOrDefault();
                if (bottom != null && table != null)
                {
                    dock.Children.Remove(bottom);
                    dock.Children.Remove(table);
                    bottom.Height = double.NaN;
                    var split = new Grid();
                    split.RowDefinitions.Add(new()
                    {
                        Height = new GridLength(1, GridUnitType.Star),
                        MinHeight = 100
                    });
                    split.RowDefinitions.Add(new()
                    {
                        Height = new GridLength(9)
                    });
                    split.RowDefinitions.Add(new()
                    {
                        Height = new GridLength(1, GridUnitType.Star),
                        MinHeight = 100
                    });
                    split.Children.Add(table);
                    var bar = new GridSplitter { Height = 9, HorizontalAlignment = HorizontalAlignment.Stretch, Background = new SolidColorBrush(Color.FromRgb(64, 85, 107)), ResizeDirection = GridResizeDirection.Rows };
                    Grid.SetRow(bar, 1);
                    split.Children.Add(bar);
                    Grid.SetRow(bottom, 2);
                    split.Children.Add(bottom);
                    dock.Children.Add(split);
                }
            }
            ImproveLayout(tab.Content as DependencyObject);
        }
        AddLargeDetail(Weapons, WeaponDetail);
        AddLargeDetail(gearGrid, gearDetail);
        AddLargeDetail(questGrid, questDetail);
        AddLargeDetail(progressGrid, progressDetail);
        AddLargeDetail(vendorGrid, vendorDetail);
        AddLargeDetail(missingGrid, missingDetail);
        AddLargeDetail(DamageGrid, DamageDetail);
    }
    void ImproveLayout(DependencyObject? parent)
    {
        if (parent == null)
            return;
        if (parent is DataGrid table)
        {
            var weights = table.Columns.Select(c => c.Width.IsStar ? Math.Max(4, c.Width.Value * 4) : Math.Max(1, c.Width.Value / 100)).ToArray();
            void Fit()
            {
                var available = Math.Max(100, table.ActualWidth - 25);
                for (var i = 0; i < table.Columns.Count; i++)
                {
                    table.Columns[i].MinWidth = 70;
                    table.Columns[i].Width = new DataGridLength(Math.Max(70, available * weights[i] / weights.Sum()));
                }
            }
            table.SizeChanged += (_, _) => Fit();
            table.Loaded += (_, _) => Fit();
            foreach (var textColumn in table.Columns.OfType<DataGridTextColumn>())
            {
                var textStyle = new Style(typeof(TextBlock));
                textStyle.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));
                textStyle.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
                textColumn.ElementStyle = textStyle;
            }
            table.RowHeight = double.NaN;
            table.MinRowHeight = 30;
        }
        if (parent is Grid grid && grid.ColumnDefinitions.Count == 2 && grid.Children.OfType<ScrollViewer>().FirstOrDefault() is ScrollViewer detail && Grid.GetColumn(detail) == 1)
        {
            grid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
            grid.ColumnDefinitions[1].Width = new GridLength(1, GridUnitType.Star);
            grid.ColumnDefinitions.Insert(1, new()
            {
                Width = new GridLength(9)
            });
            Grid.SetColumn(detail, 2);
            var bar = new GridSplitter { Width = 9, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, ResizeDirection = GridResizeDirection.Columns, Background = new SolidColorBrush(Color.FromRgb(64, 85, 107)) };
            Grid.SetColumn(bar, 1);
            grid.Children.Add(bar);
        }
        foreach (var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>().ToList())
            ImproveLayout(child);
    }
    void AddLargeDetail(DataGrid table, TextBlock detail)
    {
        table.MouseDoubleClick += (_, _) => { if (table.SelectedItem != null) ShowReadingWindow(detail.Text); };
        var menu = new ContextMenu();
        var item = new MenuItem { Header = "Open full-size details" };
        item.Click += (_, _) => ShowReadingWindow(detail.Text);
        menu.Items.Add(item);
        table.ContextMenu = menu;
    }
    void ShowReadingWindow(string text)
    {
        var box = new TextBox { Text = text, IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, FontSize = 17, Padding = new Thickness(22), Background = new SolidColorBrush(Color.FromRgb(22, 35, 51)), Foreground = Brushes.White };
        new Window { Title = "Destiny Companion — details", Owner = this, Width = Math.Min(1000, SystemParameters.WorkArea.Width), Height = Math.Min(800, SystemParameters.WorkArea.Height), Content = box, WindowStartupLocation = WindowStartupLocation.CenterOwner }.Show();
    }
}



