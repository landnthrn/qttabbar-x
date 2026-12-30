using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace QTTabBarLib {
    internal enum RenameProblem { None, BadName, TooLong, NameTaken, Failed }

    internal enum LetterCase { Keep, Lower, Upper, Title }

    internal sealed class RenameItem {
        public string Folder { get; set; }
        public string OldName { get; set; }
        public string NewName { get; set; }
        public bool IsFolder { get; set; }
        public RenameProblem Problem { get; set; }
        // what windows says when it doesn't work.
        public string Error { get; set; }

        public bool Changes {
            get { return OldName != NewName; }
        }
    }

    internal sealed class RenameRules {
        // empty keeps the names. # is replaced by a number, ### by one with at least 3 digits.
        public string NewName = "";
        public int FirstNumber = 1;
        public string Find = "";
        public string Replace = "";
        public bool MatchCase, UseRegex, ChangeExtension;
        public LetterCase Letters;
    }

    // plans and does it for the batch rename window.
    // renames many files and folders at once. it never overwrites anything.
    internal static class BatchRename {
        private const int MaxPath = 259;
        private static readonly TimeSpan RegexTime = TimeSpan.FromMilliseconds(200);
        private static readonly Regex Reserved = new Regex(@"^(con|prn|aux|nul|com[0-9]|lpt[0-9])(\.|$)", RegexOptions.IgnoreCase);

        // what is in the folder, in the order that explorer sorts names. hidden and system files are left out.
        public static List<RenameItem> Collect(string folder, bool files, bool folders, bool subfolders, int max) {
            List<RenameItem> items = new List<RenameItem>();
            Queue<string> waiting = new Queue<string>();
            waiting.Enqueue(folder);
            while(waiting.Count > 0 && items.Count < max) {
                string current = waiting.Dequeue();
                List<FileSystemInfo> found;
                try {
                    found = new DirectoryInfo(current).GetFileSystemInfos()
                            .Where(info => (info.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0).ToList();
                }
                catch(Exception e) when(e is IOException || e is UnauthorizedAccessException) {
                    continue;
                }
                found.Sort((a, b) => StrCmpLogicalW(a.Name, b.Name));
                foreach(FileSystemInfo info in found) {
                    bool isFolder = info is DirectoryInfo;
                    if(isFolder ? folders : files) {
                        items.Add(new RenameItem { Folder = current, OldName = info.Name, NewName = info.Name, IsFolder = isFolder });
                    }
                    // a link can lead back to a folder above it.
                    if(isFolder && subfolders && (info.Attributes & FileAttributes.ReparsePoint) == 0) waiting.Enqueue(info.FullName);
                }
            }
            return items.Take(max).ToList();
        }

        // fills in the new names and what is wrong with them. throws ArgumentException for a broken regular expression.
        public static void Plan(List<RenameItem> items, RenameRules rules) {
            Regex find = null;
            if(rules.Find.Length > 0) {
                find = new Regex(rules.UseRegex ? rules.Find : Regex.Escape(rules.Find),
                        rules.MatchCase ? RegexOptions.None : RegexOptions.IgnoreCase, RegexTime);
            }
            string replace = rules.UseRegex ? rules.Replace : rules.Replace.Replace("$", "$$");
            Dictionary<string, int> numbers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach(RenameItem item in items) {
                int number;
                if(!numbers.TryGetValue(item.Folder, out number)) number = rules.FirstNumber;
                numbers[item.Folder] = number + 1;
                string extension = item.IsFolder ? "" : Path.GetExtension(item.OldName);
                string name = item.OldName.Substring(0, item.OldName.Length - extension.Length);
                if(rules.NewName.Length > 0) name = Number(rules.NewName, number);
                if(rules.ChangeExtension) {
                    name += extension;
                    extension = "";
                }
                try {
                    if(find != null) name = find.Replace(name, replace);
                }
                catch(RegexMatchTimeoutException) {
                }
                item.NewName = Letters(name, rules.Letters) + extension;
                item.Error = null;
                item.Problem = !item.Changes ? RenameProblem.None : Check(item);
            }
            FindTakenNames(items);
        }

        private static string Number(string pattern, int number) {
            if(pattern.IndexOf('#') == -1) pattern += " #";
            return Regex.Replace(pattern, "#+", match => number.ToString("D" + match.Length, CultureInfo.InvariantCulture));
        }

        private static string Letters(string name, LetterCase letters) {
            TextInfo text = CultureInfo.CurrentCulture.TextInfo;
            switch(letters) {
                case LetterCase.Lower: return text.ToLower(name);
                case LetterCase.Upper: return text.ToUpper(name);
                case LetterCase.Title: return text.ToTitleCase(text.ToLower(name));
                default: return name;
            }
        }

        private static RenameProblem Check(RenameItem item) {
            string name = item.NewName;
            if(name.Trim(' ', '.').Length == 0 || name.EndsWith(" ") || name.EndsWith(".") || name.StartsWith(" ")
                    || name.IndexOfAny(Path.GetInvalidFileNameChars()) != -1 || Reserved.IsMatch(name)) {
                return RenameProblem.BadName;
            }
            return item.Folder.Length + 1 + name.Length > MaxPath ? RenameProblem.TooLong : RenameProblem.None;
        }

        // a name is free when nothing has it, or when the one that has it gets another name too.
        private static void FindTakenNames(List<RenameItem> items) {
            foreach(IGrouping<string, RenameItem> folder in items.GroupBy(item => item.Folder, StringComparer.OrdinalIgnoreCase)) {
                HashSet<string> old = new HashSet<string>(folder.Select(item => item.OldName), StringComparer.OrdinalIgnoreCase);
                HashSet<RenameItem> onDisk = new HashSet<RenameItem>(folder.Where(item =>
                        Moves(item) && !old.Contains(item.NewName) && Exists(Path.Combine(item.Folder, item.NewName))));
                bool again = true;
                // one that can't be renamed keeps its name, which can be in the way of another one.
                while(again) {
                    again = false;
                    HashSet<string> taken = new HashSet<string>(folder.Where(item => !Moves(item)).Select(item => item.OldName),
                            StringComparer.OrdinalIgnoreCase);
                    foreach(RenameItem item in folder.Where(Moves).ToList()) {
                        if(taken.Add(item.NewName) && !onDisk.Contains(item)) continue;
                        item.Problem = RenameProblem.NameTaken;
                        again = true;
                    }
                }
            }
        }

        private static bool Moves(RenameItem item) {
            return item.Changes && item.Problem == RenameProblem.None;
        }

        // renames the items that change and have no problem. the ones that worked are returned as items that undo it.
        public static List<RenameItem> Execute(List<RenameItem> items, bool undo) {
            List<RenameItem> done = new List<RenameItem>();
            // from the inside to the outside, so the folders of the items keep their names until it's their turn.
            // back again it's the other way around.
            List<IGrouping<string, RenameItem>> folders = items.Where(Moves).GroupBy(item => item.Folder, StringComparer.OrdinalIgnoreCase)
                    .OrderBy(folder => folder.Key.Count(c => c == '\\') * (undo ? 1 : -1)).ToList();
            foreach(IGrouping<string, RenameItem> folder in folders) {
                HashSet<string> old = new HashSet<string>(folder.Select(item => item.OldName), StringComparer.OrdinalIgnoreCase);
                Dictionary<RenameItem, string> parked = new Dictionary<RenameItem, string>();
                // names that go around in a circle: those files step aside first.
                foreach(RenameItem item in folder.Where(item => old.Contains(item.NewName))) {
                    string aside = "~" + Guid.NewGuid().ToString("N").Substring(0, 12) + ".tmp";
                    if(Rename(item, item.OldName, aside)) parked[item] = aside;
                }
                // they come last, when the names they want are free.
                foreach(RenameItem item in folder.Where(item => item.Problem == RenameProblem.None).OrderBy(parked.ContainsKey)) {
                    string from;
                    bool isParked = parked.TryGetValue(item, out from);
                    if(Rename(item, isParked ? from : item.OldName, item.NewName)) {
                        done.Add(new RenameItem { Folder = item.Folder, OldName = item.NewName, NewName = item.OldName, IsFolder = item.IsFolder });
                    }
                    else if(isParked) {
                        string error = item.Error;
                        PutBack(item, from);
                        item.Error = error;
                    }
                }
            }
            return done;
        }

        // the old name can be gone by now, then it gets a number.
        private static void PutBack(RenameItem item, string aside) {
            string extension = item.IsFolder ? "" : Path.GetExtension(item.OldName);
            string name = item.OldName.Substring(0, item.OldName.Length - extension.Length);
            for(int i = 1; i < 100; i++) {
                if(Rename(item, aside, i == 1 ? item.OldName : name + " (" + i + ")" + extension)) break;
            }
            item.Problem = RenameProblem.Failed;
        }

        private static bool Rename(RenameItem item, string from, string to) {
            try {
                string source = Path.Combine(item.Folder, from), target = Path.Combine(item.Folder, to);
                // both fail when the target exists.
                if(item.IsFolder) {
                    Directory.Move(source, target);
                }
                else {
                    File.Move(source, target);
                }
                return true;
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) {
                item.Problem = RenameProblem.Failed;
                item.Error = e.Message.Trim();
                return false;
            }
        }

        private static bool Exists(string path) {
            return File.Exists(path) || Directory.Exists(path);
        }

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int StrCmpLogicalW(string x, string y);
    }
}
