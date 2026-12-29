// Ortak çizgi ikonları ekrana koyar. Çizimler Ikonlar.cs içinde (adlar aynı); yazıyla aynı renkte.
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

static class MenuSimge
{
    public static Viewbox Ciz(string cizim, double boy = 18)
    {
        var y = new Path { Data = Geometry.Parse(cizim), StrokeThickness = 1.4, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round }; y.SetResourceReference(Shape.StrokeProperty, "Yazi");
        return new Viewbox { Width = boy, Height = boy, Child = new Canvas { Width = 24, Height = 24, Children = { y } } };
    }
}
