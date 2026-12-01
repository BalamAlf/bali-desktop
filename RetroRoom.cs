using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace BaliDesktop
{
    static class RetroRoom
    {
        static ImageBrush Texture(string color,bool timber)
        {
            int size=128;
            var baseColor=(Color)ColorConverter.ConvertFromString(color);
            var bytes=new byte[size*size*4];var random=new Random(timber?23:57);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                int joint=(x+(y/8%2)*24)%48;
                int tone=random.Next(-5,6)+(timber?(int)(5*Math.Sin(x*.12+Math.Sin(y*2))):0);
                if(y%8==0 || joint==0)tone-=timber?20:10;
                else if(y%8==1 || joint==1)tone+=9;
                int offset=4*(x+y*size);
                bytes[offset]=(byte)Math.Max(0,Math.Min(255,baseColor.B+tone));
                bytes[offset+1]=(byte)Math.Max(0,Math.Min(255,baseColor.G+tone));
                bytes[offset+2]=(byte)Math.Max(0,Math.Min(255,baseColor.R+tone));bytes[offset+3]=255;
            }
            var bmp=BitmapSource.Create(size,size,96,96,PixelFormats.Bgra32,null,bytes,size*4);bmp.Freeze();
            var brush=new ImageBrush(bmp);brush.Freeze();return brush;
        }
        static void Surface(Model3DGroup scene,Brush brush,params Point3D[] points)
        {
            var mesh=new MeshGeometry3D{Positions=new Point3DCollection(points),TriangleIndices=new Int32Collection(new[]{0,1,2,0,2,3}),
                TextureCoordinates=new PointCollection(new[]{new Point(0,0),new Point(1,0),new Point(1,1),new Point(0,1)})};
            var material=new DiffuseMaterial(brush);
            scene.Children.Add(new GeometryModel3D(mesh,material){BackMaterial=material});
        }
        internal static BitmapSource Shell(bool night,string left,string right)
        {
            const double height=.329;
            var origin=new Point3D(0,0,0);var x=new Point3D(1,0,0);var z=new Point3D(0,0,1);
            var scene=new Model3DGroup();
            scene.Children.Add(new AmbientLight(Color.FromRgb(174,166,153)));
            scene.Children.Add(new DirectionalLight(Color.FromRgb(120,112,98),new Vector3D(-1,-2,-.6)));
            Surface(scene,Texture(night?"#735140":"#A3724B",true),origin,x,new Point3D(1,0,1),z);
            Surface(scene,Texture(left,false),origin,z,new Point3D(0,height,1),new Point3D(0,height,0));
            Surface(scene,Texture(right,false),origin,x,new Point3D(1,height,0),new Point3D(0,height,0));
            var direction=new Vector3D(-1,-.5748,-1);var aim=new Point3D(0,-.13,0);
            var view=new Viewport3D{Camera=new OrthographicCamera(aim-direction*3,direction,new Vector3D(0,1,0),620/(255*Math.Sqrt(2)))};
            view.Children.Add(new ModelVisual3D{Content=scene});var size=new Size(620,365);
            view.Measure(size);view.Arrange(new Rect(size));view.UpdateLayout();
            var image=new RenderTargetBitmap(620,365,96,96,PixelFormats.Pbgra32);image.Render(view);image.Freeze();return image;
        }
    }
}