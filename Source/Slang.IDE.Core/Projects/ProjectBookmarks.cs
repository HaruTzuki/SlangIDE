using Slang.IDE.Cache.Queries;

namespace Slang.IDE.Core.Projects
{
    public sealed record BookmarkEntry(string Name, Guid FileId, string FilePath, int Line);

    /// <summary>
    /// Bookmarks of the open project. They live in the shared cache database (the same table the
    /// WinForms IDE uses), keyed by the project file id.
    /// </summary>
    public static class ProjectBookmarks
    {
        public static IReadOnlyList<BookmarkEntry> LoadAll()
        {
            var fileIds = Sessions.SlangProject.Files.Select(f => f.Id).ToHashSet();

            return BookmarkQueriesCollection.FetchAll()
                .Where(b => Guid.TryParse(b.Id, out var id) && fileIds.Contains(id))
                .Select(b => new BookmarkEntry(b.Name, Guid.Parse(b.Id), b.FilePath, b.Line))
                .OrderBy(b => b.FilePath, StringComparer.OrdinalIgnoreCase)
                .ThenBy(b => b.Line)
                .ToList();
        }

        /// <summary>Makes the stored bookmarks of one file match <paramref name="lines"/> (1 based).</summary>
        public static void SetLines(Guid fileId, IEnumerable<int> lines)
        {
            var wanted = lines.Distinct().ToHashSet();
            var current = LoadAll().Where(b => b.FileId == fileId).ToList();
            var id = fileId.ToString();

            foreach (var stale in current.Where(b => !wanted.Contains(b.Line)))
            {
                BookmarkQueriesCollection.Delete(id, stale.FilePath, stale.Line);
            }

            // Names count up inside this project only: the next number after the highest one in use.
            var next = LoadAll().Select(b => NumberOf(b.Name)).DefaultIfEmpty(0).Max() + 1;
            var path = ProjectItems.GetFullPath(fileId);
            foreach (var line in wanted.Where(l => current.All(b => b.Line != l)).OrderBy(l => l))
            {
                BookmarkQueriesCollection.Insert(id, $"Bookmark{next++}", path, line);
            }
        }

        private static int NumberOf(string name)
            => name.StartsWith("Bookmark", StringComparison.Ordinal) && int.TryParse(name.AsSpan("Bookmark".Length), out var n) ? n : 0;

        /// <summary>Removes the bookmarks of this project only (other projects keep theirs).</summary>
        public static void RemoveAll()
        {
            foreach (var bookmark in LoadAll())
            {
                BookmarkQueriesCollection.Delete(bookmark.FileId.ToString(), bookmark.FilePath, bookmark.Line);
            }
        }
    }
}
