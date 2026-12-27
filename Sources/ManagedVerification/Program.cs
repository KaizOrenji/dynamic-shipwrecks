using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Meitou.Data.Fcs;

if (args.Length < 2)
{
    Console.Error.WriteLine("Verification <Meitou> package <folder> | verify <Kenshi> <mod> <new output> <en_GB|fr_FR|de_DE>");
    return 2;
}

string game = Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    string path = Path.Combine(game, name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};
return Run(args[1..]);

[MethodImpl(MethodImplOptions.NoInlining)]
static int Run(string[] args)
{
    if (args is ["package", var folder])
    {
        string file = Path.Combine(folder, "Dynamic Shipwrecks.mod");
        FcsWriter.WriteFile(new FcsFile { Author = "Kenshi Projects", Description = "Dynamic Shipwrecks", NextId = 1 }, file);
        return FcsReader.ReadFile(file).Records.Count == 0 ? 0 : 1;
    }

    if (args is ["verify", var install, var staged, var output, var language] &&
        language is "en_GB" or "fr_FR" or "de_DE")
    {
        Meitou.Content.ModList.UseNoMods();
        Meitou.Data.World.LoadCaches.Root = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!, "cache");
        new Integration(language).Run(install, staged, output);
        return 0;
    }

    return 2;
}

