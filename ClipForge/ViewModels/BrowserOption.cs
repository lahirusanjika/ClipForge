namespace ClipForge.ViewModels;

public sealed class BrowserOption
{
    public BrowserOption(string id, string name)
    {
        Id = id;
        Name = name;
    }

    public string Id { get; }
    public string Name { get; }
}
