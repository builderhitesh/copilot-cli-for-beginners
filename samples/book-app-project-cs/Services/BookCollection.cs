using System.Text.Json;
using System.IO;
using System.Threading;
using BookApp.Models;

namespace BookApp.Services;

public class BookCollection
{
    private readonly string _dataFile;
    private List<Book> _books = new List<Book>();

    private readonly object _fileLock = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public BookCollection(string? dataFile = null)
    {
        // Resolve and validate path
        var baseDir = Path.GetFullPath(AppContext.BaseDirectory);

        if (string.IsNullOrWhiteSpace(dataFile))
        {
            _dataFile = Path.Combine(baseDir, "data.json");
        }
        else
        {
            var candidate = Path.GetFullPath(dataFile);
            if (Path.IsPathRooted(dataFile) && !candidate.StartsWith(baseDir, StringComparison.Ordinal))
            {
                throw new ArgumentException("Absolute data file paths must be inside the application base directory for safety.");
            }

            _dataFile = candidate;
        }

        var dir = Path.GetDirectoryName(_dataFile) ?? baseDir;
        Directory.CreateDirectory(dir);

        LoadBooks();
    }

    public IReadOnlyList<Book> Books
    {
        get
        {
            lock (_fileLock)
            {
                return _books.ToList().AsReadOnly();
            }
        }
    }

    private void LoadBooks()
    {
        try
        {
            if (!File.Exists(_dataFile))
            {
                _books = new List<Book>();
                return;
            }

            var json = File.ReadAllText(_dataFile);
            var list = JsonSerializer.Deserialize<List<Book>>(json, JsonOptions);
            _books = list ?? new List<Book>();
        }
        catch (FileNotFoundException)
        {
            _books = new List<Book>();
        }
        catch (JsonException)
        {
            Console.WriteLine("Warning: data.json is corrupted. Starting with empty collection.");
            _books = new List<Book>();
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Error reading data file: {ex.Message}");
            _books = new List<Book>();
        }
    }

    private void SaveBooks()
    {
        // Lock in-process to protect _books and coordinate saves
        lock (_fileLock)
        {
            var dir = Path.GetDirectoryName(_dataFile) ?? AppContext.BaseDirectory;
            var lockFile = _dataFile + ".lock";

            // Acquire cross-process exclusive lock using a lock file
            try
            {
                using (var lockFs = new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
                {
                    // write to temp file in same directory to ensure atomic replace
                    var tempFile = Path.Combine(dir, Path.GetRandomFileName());
                    var json = JsonSerializer.Serialize(_books, JsonOptions);
                    File.WriteAllText(tempFile, json);

                    try
                    {
                        if (File.Exists(_dataFile))
                        {
                            File.Replace(tempFile, _dataFile, null);
                        }
                        else
                        {
                            File.Move(tempFile, _dataFile);
                        }
                    }
                    catch (IOException ex)
                    {
                        // Attempt a simple fallback: overwrite
                        try
                        {
                            File.Copy(tempFile, _dataFile, true);
                            File.Delete(tempFile);
                        }
                        catch (Exception inner)
                        {
                            Console.WriteLine($"Error saving data file after fallback: {inner.Message}");
                        }

                        Console.WriteLine($"Error saving data file: {ex.Message}");
                    }
                }
            }
            catch (IOException ex)
            {
                Console.WriteLine($"Could not acquire file lock for saving: {ex.Message}");
            }
        }
    }

    public Book AddBook(string title, string author, int year)
    {
        lock (_fileLock)
        {
            var book = new Book { Title = title, Author = author, Year = year };
            _books.Add(book);
            SaveBooks();
            return book;
        }
    }

    public List<Book> ListBooks()
    {
        lock (_fileLock)
        {
            return _books.ToList();
        }
    }

    public Book? FindBookByTitle(string title)
    {
        lock (_fileLock)
        {
            return _books.Find(b => b.Title.Equals(title, StringComparison.OrdinalIgnoreCase));
        }
    }
    
    // Returns all books whose title contains the query (case-insensitive)
    public List<Book> FindByTitle(string titleQuery)
    {
        if (string.IsNullOrWhiteSpace(titleQuery)) return new List<Book>();
        lock (_fileLock)
        {
            return _books
                .Where(b => b.Title.Contains(titleQuery, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }

    public bool MarkAsRead(string title)
    {
        lock (_fileLock)
        {
            var book = _books.Find(b => b.Title.Equals(title, StringComparison.OrdinalIgnoreCase));
            if (book is null) return false;
            book.Read = true;
            SaveBooks();
            return true;
        }
    }

    public bool RemoveBook(string title)
    {
        lock (_fileLock)
        {
            var book = _books.Find(b => b.Title.Equals(title, StringComparison.OrdinalIgnoreCase));
            if (book is null) return false;
            _books.Remove(book);
            SaveBooks();
            return true;
        }
    }

    public List<Book> FindByAuthor(string author)
    {
        if (string.IsNullOrWhiteSpace(author)) return new List<Book>();
        lock (_fileLock)
        {
            return _books
                .Where(b => b.Author.Contains(author, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }
}
