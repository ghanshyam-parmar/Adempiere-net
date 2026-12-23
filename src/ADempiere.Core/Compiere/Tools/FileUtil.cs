using Compiere.Util;

namespace Compiere.Tools;

/// <summary>
/// Recursive file utility (list, replace, latex-strip, license header).
/// Port of <c>org.compiere.tools.FileUtil</c>.
/// </summary>
/// <remarks>
/// Java's <c>main</c> (a developer harness with hard-coded paths) is not ported.
/// </remarks>
public class FileUtil
{
    /// <summary>The license header used by the License action.</summary>
    public const string COPYRIGHT =
        "/******************************************************************************\n"
        + " * Product: Adempiere ERP & CRM Smart Business Solution                       *\n"
        + " * Copyright (C) 1999-2007 Adempiere, Inc. All Rights Reserved.               *\n"
        + " * This program is free software; you can redistribute it and/or modify it    *\n"
        + " * under the terms version 2 of the GNU General Public License as published   *\n"
        + " * by the Free Software Foundation. This program is distributed in the hope   *\n"
        + " * that it will be useful, but WITHOUT ANY WARRANTY; without even the implied *\n"
        + " * warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.           *\n"
        + " * See the GNU General Public License for more details.                       *\n"
        + " * You should have received a copy of the GNU General Public License along    *\n"
        + " * with this program; if not, write to the Free Software Foundation, Inc.,    *\n"
        + " * 59 Temple Place, Suite 330, Boston, MA 02111-1307 USA.                     *\n"
        + " ******************************************************************************/\n";

    /// <summary>The supported actions.</summary>
    public static readonly string[] ACTIONS = ["List", "Replace", "Latex", "License"];

    private readonly FileUtilFilter m_filter = new();
    private string? m_filterString;
    private int m_count;
    private int m_actions;
    private int m_actionIndex = -1;

    /// <summary>Runs an action over a file path.</summary>
    public FileUtil(string file, string? filter, string? action, string? p1, string? p2)
        : this(new FileInfo(file), filter, action, p1, p2)
    {
    }

    /// <summary>Runs an action over a file.</summary>
    public FileUtil(FileInfo? file, string? filter, string? action, string? p1, string? p2)
    {
        if (string.IsNullOrEmpty(action))
        {
            Console.Error.WriteLine("FileUtil: No Action");
        }
        else if (!ValidAction(action!))
        {
            Console.Error.WriteLine("FileUtil: Action not valid: " + action + string.Join(",", ACTIONS));
        }
        else if (file is null)
        {
            Console.Error.WriteLine("FileUtil: No Input file");
        }
        else if (!file.Exists)
        {
            Console.Error.WriteLine("FileUtil: Input file does not exist: " + file.FullName);
        }
        else
        {
            Console.WriteLine("FileUtil (" + file.FullName + ", Filter=" + filter + ", Action=" + action + ")");
            m_filterString = filter;
            ProcessFile(file, p1, p2);
            Console.WriteLine("FileUtil  Process count = " + m_count + "  actions=" + m_actions);
        }
    }

    /// <summary>Validates and records the action.</summary>
    private bool ValidAction(string action)
    {
        for (var i = 0; i < ACTIONS.Length; i++)
        {
            if (ACTIONS[i] == action)
            {
                m_actionIndex = i;
                return true;
            }
        }

        return false;
    }

    /// <summary>Recursively processes a file or directory.</summary>
    private void ProcessFile(FileSystemInfo? file, string? p1, string? p2)
    {
        if (file is null || !file.Exists)
        {
            return;
        }

        if (file is DirectoryInfo dir)
        {
            foreach (var child in dir.GetFiles())
            {
                if (m_filter.Accept(GetFilterString(), child.Name))
                {
                    ProcessFile(child, p1, p2);
                }
            }

            foreach (var childDir in dir.GetDirectories())
            {
                if (m_filter.Accept(GetFilterString(), childDir.Name))
                {
                    ProcessFile(childDir, p1, p2);
                }
            }
        }
        else
        {
            Console.WriteLine(" ProcessFile=" + file.FullName);
            m_count++;
            ProcessFileAction((FileInfo)file, p1, p2);
        }
    }

    /// <summary>Runs the selected action on one file.</summary>
    private void ProcessFileAction(FileInfo file, string? p1, string? p2)
    {
        try
        {
            switch (m_actionIndex)
            {
                case 0: // List
                    break;
                case 1: // Replace
                    ReplaceString(file, p1, p2);
                    break;
                case 2: // Latex
                    Latex(file);
                    break;
                case 3: // License
                    License(file);
                    break;
            }
        }
        catch
        {
            // Ignored, as in Java.
        }
    }

    /// <summary>Replaces a string in each line of the file.</summary>
    private void ReplaceString(FileInfo file, string? from, string? to)
    {
        if (from is null || to is null)
        {
            return;
        }

        var fileName = file.FullName;
        var tempPath = fileName + ".tmp";
        var found = false;
        var lineNo = 0;

        using (var reader = new StreamReader(file.OpenRead()))
        using (var writer = new StreamWriter(tempPath, false))
        {
            while (reader.ReadLine() is { } line)
            {
                lineNo++;
                if (line.Contains(from, StringComparison.Ordinal))
                {
                    found = true;
                    Console.WriteLine("  " + lineNo + ": " + line);
                    line = Compiere.Util.Util.Replace(line, from, to) ?? line;
                    m_actions++;
                }

                writer.WriteLine(line);
            }
        }

        if (found)
        {
            var oldPath = fileName + ".old";
            if (File.Exists(oldPath))
            {
                File.Delete(oldPath);
            }

            File.Move(fileName, oldPath);
            File.Move(tempPath, fileName);
            File.Delete(oldPath);
            Console.WriteLine(" - File updated: " + fileName);
        }
        else if (File.Exists(tempPath))
        {
            File.Delete(tempPath);
        }
    }

    /// <summary>Strips LaTeX markup from the file into a <c>.txt</c> file.</summary>
    private static void Latex(FileInfo file)
    {
        var fileName = file.FullName;
        var outPath = fileName + ".txt";
        var lineNo = 0;

        using (var reader = new StreamReader(file.OpenRead()))
        using (var writer = new StreamWriter(outPath, false))
        {
            while (reader.ReadLine() is { } line)
            {
                lineNo++;
                var ignore = false;
                var sb = new System.Text.StringBuilder();
                foreach (var c in line)
                {
                    if (c == '\\')
                    {
                        ignore = true;
                    }
                    else if (c == '{')
                    {
                        ignore = false;
                    }
                    else if (c == '}')
                    {
                        // Ignored.
                    }
                    else if (!ignore)
                    {
                        sb.Append(c);
                    }
                }

                writer.WriteLine(sb.ToString());
            }
        }

        Console.WriteLine("File " + fileName + " - lines=" + lineNo);
    }

    /// <summary>Inserts the license header after the package statement.</summary>
    private void License(FileInfo file)
    {
        var fileName = file.FullName;
        var isJava = fileName.EndsWith(".java", StringComparison.Ordinal);
        var tempPath = fileName + ".tmp";
        var found = false;

        using (var reader = new StreamReader(file.OpenRead()))
        using (var writer = new StreamWriter(tempPath, false))
        {
            writer.Write(COPYRIGHT);

            while (reader.ReadLine() is { } line)
            {
                if (!found && line.StartsWith("package ", StringComparison.Ordinal) && isJava)
                {
                    found = true;
                }

                if (found)
                {
                    writer.WriteLine(line);
                }
            }
        }

        if (found)
        {
            var oldPath = fileName + ".old";
            if (File.Exists(oldPath))
            {
                File.Delete(oldPath);
            }

            File.Move(fileName, oldPath);
            File.Move(tempPath, fileName);
            File.Delete(oldPath);
        }
        else
        {
            Console.Error.WriteLine(" - No Copyright - " + fileName);
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    /// <summary>The configured filter string.</summary>
    internal string? GetFilterString() => m_filterString;

    /// <summary>Filename filter (directories always pass, files must contain the filter).</summary>
    internal sealed class FileUtilFilter
    {
        /// <summary>Whether the entry should be processed.</summary>
        public bool Accept(string? filterString, string? name)
        {
            if (name is null)
            {
                return false;
            }

            if (string.IsNullOrEmpty(filterString))
            {
                return true;
            }

            // Ignore editor backup files and this utility itself.
            if (name.Contains('~', StringComparison.Ordinal) || name == "FileUtil.java")
            {
                return false;
            }

            return name.Contains(filterString, StringComparison.Ordinal);
        }
    }
}
