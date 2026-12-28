namespace RadioWebControl.Core.Services;

/// <summary>Puts a default file in place the first time it is wanted.</summary>
public static class DefaultFile
{
    /// <summary>
    /// Copies <paramref name="source"/> to <paramref name="target"/> if nothing is
    /// there. Safe when several requests do it at once: the copy is made under
    /// another name and moved into place, so nobody reads half a file, and the
    /// ones that come second keep the file that is there.
    /// </summary>
    public static void Ensure(string source, string target)
    {
        if (File.Exists(target)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var temp = $"{target}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.Copy(source, temp);
            File.Move(temp, target, overwrite: false);
        }
        catch (IOException) when (File.Exists(target))
        {
            // Another request put it there first.
        }
        finally
        {
            File.Delete(temp);
        }
    }
}
