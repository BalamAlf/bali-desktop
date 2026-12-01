using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        static ResourceDictionary FloatingMenuResources(bool light)
        {
            const string xaml = @"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style TargetType='ContextMenu'>
    <Setter Property='HasDropShadow' Value='False'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ContextMenu'>
      <Border Background='{DynamicResource MenuSurface}' BorderBrush='{DynamicResource MenuOutline}' BorderThickness='1' CornerRadius='12' Padding='6'>
        <ScrollViewer VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'><ItemsPresenter KeyboardNavigation.DirectionalNavigation='Cycle'/></ScrollViewer>
      </Border>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='MenuItem'>
    <Setter Property='Foreground' Value='{DynamicResource MenuInk}'/>
    <Setter Property='FontFamily' Value='Segoe UI'/>
    <Setter Property='FontSize' Value='14'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='MenuItem'>
      <Grid>
        <Border x:Name='Row' Background='Transparent' CornerRadius='7' MinHeight='38' Padding='10,0'>
          <Grid>
            <Grid.ColumnDefinitions><ColumnDefinition Width='26'/><ColumnDefinition Width='*'/><ColumnDefinition Width='17'/></Grid.ColumnDefinitions>
            <ContentPresenter ContentSource='Icon' HorizontalAlignment='Left' VerticalAlignment='Center' TextElement.Foreground='{DynamicResource MenuAccent}'/>
            <ContentPresenter Grid.Column='1' ContentSource='Header' VerticalAlignment='Center' RecognizesAccessKey='True' Margin='3,0,12,0'/>
            <Path x:Name='Arrow' Grid.Column='2' Data='M0,0 L4,4 L0,8' Stroke='{DynamicResource MenuAccent}' StrokeThickness='1.5' HorizontalAlignment='Right' VerticalAlignment='Center' Visibility='Hidden'/>
          </Grid>
        </Border>
        <Popup x:Name='PART_Popup' Placement='Right' PlacementTarget='{Binding ElementName=Row}' IsOpen='{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}, Mode=OneWay}' AllowsTransparency='True' Focusable='False'>
          <Border Background='{DynamicResource MenuSurface}' BorderBrush='{DynamicResource MenuOutline}' BorderThickness='1' CornerRadius='10' Padding='5'>
            <ScrollViewer VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'><ItemsPresenter KeyboardNavigation.DirectionalNavigation='Cycle'/></ScrollViewer>
          </Border>
        </Popup>
      </Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='HasItems' Value='True'><Setter TargetName='Arrow' Property='Visibility' Value='Visible'/></Trigger>
        <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='Row' Property='Background' Value='{DynamicResource MenuHover}'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='Row' Property='Opacity' Value='0.6'/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
</ResourceDictionary>";
            var resources=(ResourceDictionary)XamlReader.Parse(xaml);
            resources["MenuSurface"]=ColorOf(light?"#F5FAFD":"#142B3B");
            resources["MenuOutline"]=ColorOf(light?"#A6BEC9":"#456373");
            resources["MenuInk"]=ColorOf(light?"#193442":"#ECF4F7");
            resources["MenuAccent"]=ColorOf(light?"#256983":"#98CCDD");
            resources["MenuHover"]=ColorOf(light?"#D7E9F0":"#25485C");
            return resources;
        }
    }
}
