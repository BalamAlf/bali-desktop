using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        static void RecoveryStyles(ResourceDictionary resources,Brush foreground,Brush panel,Brush surface)
        {
            resources[SystemColors.HighlightBrushKey]=surface;
            resources[SystemColors.HighlightTextBrushKey]=foreground;
            resources[SystemColors.InactiveSelectionHighlightBrushKey]=surface;
            resources[SystemColors.InactiveSelectionHighlightTextBrushKey]=foreground;
            resources[SystemColors.MenuBrushKey]=panel;
            resources[SystemColors.MenuTextBrushKey]=foreground;
            resources[SystemColors.InfoBrushKey]=panel;
            resources[SystemColors.InfoTextBrushKey]=foreground;
            foreach(var type in new[]{typeof(ListBox),typeof(ListView),typeof(DataGrid),typeof(CheckBox),typeof(RadioButton),
                typeof(Button),typeof(PasswordBox),typeof(Menu),typeof(MenuItem),typeof(ContextMenu),typeof(ToolTip)})
            {
                var style=new Style(type);
                style.Setters.Add(new Setter(Control.ForegroundProperty,foreground));
                style.Setters.Add(new Setter(Control.BackgroundProperty,typeof(Button).IsAssignableFrom(type)?surface:panel));
                style.Setters.Add(new Setter(Control.BorderBrushProperty,surface));
                if(type==typeof(DataGrid))
                {
                    style.Setters.Add(new Setter(DataGrid.RowBackgroundProperty,panel));
                    style.Setters.Add(new Setter(DataGrid.AlternatingRowBackgroundProperty,panel));
                }
                if(type==typeof(PasswordBox))style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,36d));
                if(type==typeof(CheckBox) || type==typeof(RadioButton))style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,25d));
                resources[type]=style;
            }
            foreach(var type in new[]{typeof(ListBoxItem),typeof(ListViewItem),typeof(ComboBoxItem)})
            {
                var style=new Style(type);
                style.Setters.Add(new Setter(Control.ForegroundProperty,foreground));
                style.Setters.Add(new Setter(Control.BackgroundProperty,panel));
                style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(6,4,6,4)));
                var selected=new Trigger{Property=Selector.IsSelectedProperty,Value=true};
                selected.Setters.Add(new Setter(Control.BackgroundProperty,surface));style.Triggers.Add(selected);
                resources[type]=style;
            }

            var combo=new Style(typeof(ComboBox));
            combo.Setters.Add(new Setter(Control.BackgroundProperty,surface));
            combo.Setters.Add(new Setter(Control.ForegroundProperty,foreground));
            combo.Setters.Add(new Setter(Control.BorderBrushProperty,foreground));
            combo.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,36d));
            combo.Setters.Add(new Setter(Control.TemplateProperty,(ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ComboBox'>
  <Grid>
    <ToggleButton Focusable='False' ClickMode='Press' Background='{TemplateBinding Background}' Foreground='{TemplateBinding Foreground}'
      IsChecked='{Binding IsDropDownOpen, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}'>
      <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'>
        <Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding Foreground}' BorderThickness='1' CornerRadius='4'>
          <DockPanel Margin='8,5'>
            <TextBlock Text='▼' FontSize='10' VerticalAlignment='Center' DockPanel.Dock='Right' Margin='8,0,0,0'/>
            <ContentPresenter VerticalAlignment='Center'/>
          </DockPanel>
        </Border>
      </ControlTemplate></ToggleButton.Template>
      <ContentPresenter Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
        ContentTemplateSelector='{TemplateBinding ItemTemplateSelector}'/>
    </ToggleButton>
    <Popup x:Name='PART_Popup' Placement='Bottom' AllowsTransparency='True' IsOpen='{TemplateBinding IsDropDownOpen}'
      Focusable='False' PopupAnimation='None'>
      <Border MinWidth='{TemplateBinding ActualWidth}' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding Foreground}' BorderThickness='1'>
        <ScrollViewer MaxHeight='285' CanContentScroll='True'><ItemsPresenter/></ScrollViewer>
      </Border>
    </Popup>
  </Grid>
</ControlTemplate>")));
            resources[typeof(ComboBox)]=combo;
        }
    }
}
