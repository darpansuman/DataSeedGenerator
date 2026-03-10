namespace SqlSeedScriptGenerator;

public static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            return App.Run(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Failed to generate script.");
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }
}
