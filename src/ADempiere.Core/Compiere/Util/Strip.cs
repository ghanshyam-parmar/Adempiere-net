namespace Compiere.Util;

/// <summary>
/// Utility that rewrites text files without CR/LF passes (removes LF, keeps CR), with backup.
/// Port of <c>org.compiere.util.Strip</c>.
/// </summary>
public class Strip
{
    private static readonly bool VERBOSE = false;

    /// <summary>Creates the utility.</summary>
    public Strip()
    {
    }

    /// <summary>Strips all files in a directory (recursively) whose name contains the marker.</summary>
    public void StripDirectory(string? directory, string? nameMustContain)
    {
        if (directory is null)
        {
            throw new ArgumentNullException(nameof(directory), "Strip: directory cannot be null");
        }

        var dir = new DirectoryInfo(directory);
        if (!dir.Exists)
        {
            throw new ArgumentException("Strip: directory  does not exist or is not a directory: " + dir);
        }

        if (VERBOSE)
        {
            Console.WriteLine("Stripping directory: " + dir);
        }

        foreach (var entry in dir.GetFileSystemInfos())
        {
            var name = entry.FullName;
            if (entry is DirectoryInfo)
            {
                StripDirectory(name, nameMustContain);
            }
            else if (nameMustContain is null || name.Contains(nameMustContain, StringComparison.Ordinal))
            {
                StripFile((FileInfo)entry, null);
            }
        }
    }

    /// <summary>Strips a file by name, optionally to an output file.</summary>
    public bool StripFile(string? infile, string? outfile)
    {
        if (infile is null)
        {
            throw new ArgumentNullException(nameof(infile), "Strip: infile cannot be null");
        }

        var inFile = new FileInfo(infile);
        var outFile = outfile is null ? null : new FileInfo(outfile);
        return StripFile(inFile, outFile);
    }

    /// <summary>Strips a file (removing LF bytes), writing to the output file or replacing the input.</summary>
    public bool StripFile(FileInfo? infile, FileInfo? outfile)
    {
        if (infile is null)
        {
            throw new ArgumentNullException(nameof(infile), "Strip: infile cannot ne null");
        }

        // Infile.
        if (!infile.Exists)
        {
            throw new ArgumentException("Strip: infile does not exist or is not a file: " + infile);
        }

        Console.WriteLine("Stripping file: " + infile);

        // Outfile.
        if (outfile is not null && infile.FullName == outfile.FullName)
        {
            outfile = null;
        }

        var tempfile = false;
        if (outfile is null)
        {
            try
            {
                var tempPath = Path.Combine(Path.GetTempPath(), "strip" + Guid.NewGuid().ToString("N") + ".txt");
                outfile = new FileInfo(tempPath);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return false;
            }

            tempfile = true;
        }

        try
        {
            if (VERBOSE)
            {
                Console.WriteLine("Creating: " + outfile);
            }

            using (outfile.Create())
            {
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return false;
        }

        if (!outfile.Exists || outfile.IsReadOnly)
        {
            throw new ArgumentException("Strip output file cannot be created or written: " + outfile);
        }

        // Copy it.
        if (!Copy(infile, outfile))
        {
            return false;
        }

        // Rename outfile.
        if (tempfile)
        {
            if (VERBOSE)
            {
                Console.Write("Renaming original: " + infile);
            }

            try
            {
                var backupPath = infile.FullName + ".bak";
                if (System.IO.File.Exists(backupPath))
                {
                    System.IO.File.Delete(backupPath);
                }

                System.IO.File.Move(infile.FullName, backupPath);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Could not rename original file: " + infile + " - " + ex.Message);
            }

            if (VERBOSE)
            {
                Console.WriteLine(" - Renaming: " + outfile + " to: " + infile);
            }

            try
            {
                System.IO.File.Move(outfile.FullName, infile.FullName);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Could not rename " + outfile + " to: " + infile + " - " + ex.Message);
            }
        }

        return true;
    }

    /// <summary>Copies a file dropping LF bytes and counting lines by CR.</summary>
    private bool Copy(FileInfo infile, FileInfo outfile)
    {
        FileStream? fis = null;
        try
        {
            fis = infile.OpenRead();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return false;
        }

        FileStream? fos = null;
        try
        {
            fos = new FileStream(outfile.FullName, FileMode.Create, FileAccess.Write); // no append
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            fis.Dispose();
            return false;
        }

        var noIn = 0;
        var noOut = 0;
        var noLines = 1;
        try
        {
            int c;
            while ((c = fis.ReadByte()) != -1)
            {
                noIn++;
                if (c != 10) // LF
                {
                    fos.WriteByte((byte)c);
                    noOut++;
                }

                if (c == 13) // CR
                {
                    noLines++;
                }
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return false;
        }
        finally
        {
            fis.Dispose();
            fos.Dispose();
        }

        Console.WriteLine("  read: " + noIn + ", written: " + noOut + " - lines: " + noLines);
        return true;
    }
}
