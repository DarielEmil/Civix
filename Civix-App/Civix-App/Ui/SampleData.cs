namespace CivixApp.Ui
{
    internal sealed class Category
    {
        public Category(string shortName, string name, string description, string icon, string background, string foreground)
        {
            ShortName = shortName;
            Name = name;
            Description = description;
            Icon = icon;
            Background = background;
            Foreground = foreground;
        }

        public string ShortName { get; }
        public string Name { get; }
        public string Description { get; }
        public string Icon { get; }
        public string Background { get; }
        public string Foreground { get; }
    }

    internal sealed class Incident
    {
        public Incident(Category category, string title, string location, string photo, string status, string background, string foreground)
        {
            Category = category;
            Title = title;
            Location = location;
            Photo = photo;
            Status = status;
            Background = background;
            Foreground = foreground;
        }

        public Category Category { get; }
        public string Title { get; }
        public string Location { get; }
        public string Photo { get; }
        public string Status { get; }
        public string Background { get; }
        public string Foreground { get; }
    }

    internal static class SampleData
    {
        public static readonly Category[] Categories =
        {
            new Category("Baches", "Baches", "Hundimientos o grietas en el pavimento", Icons.Warning, "PrimaryContainer", "OnPrimaryContainer"),
            new Category("Alumbrado", "Alumbrado público", "Farola apagada, dañada o intermitente", Icons.Light, "WarningContainer", "OnWarningContainer"),
            new Category("Basura", "Acumulación de basura", "Residuos en vía pública o contenedor lleno", Icons.Trash, "TertiaryContainer", "OnTertiaryContainer"),
            new Category("Fugas de agua", "Fugas de agua", "Tubería rota, alcantarilla o desperdicio", Icons.Water, "PrimaryContainer", "OnPrimaryContainer"),
            new Category("Aceras", "Aceras deterioradas", "Banqueta rota o rampas obstruidas", Icons.Walk, "SurfaceContainer", "OnSurface"),
            new Category("Señalización", "Señalización vial", "Semáforo apagado o señal caída", Icons.Traffic, "SecondaryContainer", "OnSecondaryContainer"),
            new Category("Otros", "Otros problemas", "Mobiliario urbano, árboles o parques", Icons.More, "SurfaceLow", "OnSurfaceVariant")
        };

        public static readonly Incident[] Incidents =
        {
            new Incident(Categories[0], "Bache profundo en Av. Álvaro Obregón", "Col. Roma Norte · a 240 m", "incident-pothole.jpg", "En proceso", "PrimaryContainer", "OnPrimaryContainer"),
            new Incident(Categories[1], "Luminaria apagada en Parque México", "Hipódromo · a 480 m", "incident-streetlight.jpg", "Pendiente", "WarningContainer", "OnWarningContainer"),
            new Incident(Categories[2], "Acumulación de residuos en Colima", "Col. Roma Norte · a 620 m", "incident-trash.jpg", "Resuelto", "SuccessContainer", "OnSuccessContainer")
        };
    }
}
