using BookApp.Models;
using BookApp.Services;

var collection = new BookCollection();

void ShowBooks(List<Book> books)
{
    if (books.Count == 0)
    {
        Console.WriteLine("No books found.");
        return;
    }

    Console.WriteLine("\nYour Book Collection:\n");

    for (int i = 0; i < books.Count; i++)
    {
        var book = books[i];
        var status = book.Read ? "✓" : " ";
        Console.WriteLine($"{i + 1}. [{status}] {book.Title} by {book.Author} ({book.Year})");
    }

    Console.WriteLine();
}

void HandleList()
{
    var books = collection.ListBooks();
    ShowBooks(books);
}

void HandleAdd()
{
    Console.WriteLine("\nAdd a New Book\n");

    Console.Write("Title: ");
    var title = Console.ReadLine()?.Trim() ?? "";

    Console.Write("Author: ");
    var author = Console.ReadLine()?.Trim() ?? "";

    Console.Write("Year: ");
    var yearStr = Console.ReadLine()?.Trim() ?? "";

    if (int.TryParse(yearStr, out var year))
    {
        collection.AddBook(title, author, year);
        Console.WriteLine("\nBook added successfully.\n");
    }
    else
    {
        Console.WriteLine($"\nError: '{yearStr}' is not a valid year.\n");
    }
}

void HandleRemove()
{
    Console.WriteLine("\nRemove a Book\n");

    Console.Write("Enter the title of the book to remove: ");
    var title = Console.ReadLine()?.Trim() ?? "";
    var book = collection.FindBookByTitle(title);
    if (book is null)
    {
        Console.WriteLine("\nNo book found with that title.\n");
        return;
    }

    Console.Write($"Found \"{book.Title}\" by {book.Author}. Remove? (y/N): ");
    var confirm = Console.ReadLine()?.Trim().ToLower();
    if (confirm == "y" || confirm == "yes")
    {
        var removed = collection.RemoveBook(title);
        Console.WriteLine(removed ? "\nBook removed.\n" : "\nFailed to remove book.\n");
    }
    else
    {
        Console.WriteLine("\nAborted.\n");
    }
}

void HandleFind()
{
    Console.WriteLine("\nFind Books by Author\n");

    Console.Write("Author name: ");
    var author = Console.ReadLine()?.Trim() ?? "";
    var books = collection.FindByAuthor(author);

    ShowBooks(books);
}

void HandleSearch(string[] args)
{
    string mode = args.Length >= 2 ? args[1].ToLower() : "";

    if (mode == "title")
    {
        Console.Write("Title query: ");
        var query = Console.ReadLine()?.Trim() ?? "";
        var books = collection.FindByTitle(query);
        ShowBooks(books);
        return;
    }

    if (mode == "author")
    {
        Console.Write("Author query: ");
        var query = Console.ReadLine()?.Trim() ?? "";
        var books = collection.FindByAuthor(query);
        ShowBooks(books);
        return;
    }

    // Interactive fallback
    Console.Write("Search by (title/author): ");
    var choice = Console.ReadLine()?.Trim().ToLower() ?? "";
    if (choice == "title")
    {
        Console.Write("Title query: ");
        var query = Console.ReadLine()?.Trim() ?? "";
        ShowBooks(collection.FindByTitle(query));
    }
    else
    {
        Console.Write("Author query: ");
        var query = Console.ReadLine()?.Trim() ?? "";
        ShowBooks(collection.FindByAuthor(query));
    }
}

void ShowHelp()
{
    Console.WriteLine("""

    Book Collection Helper

    Commands:
      list              - Show all books
      add               - Add a new book
      remove            - Remove a book by title
      find              - Find books by author
      search [title|author] - Search books by title or author (supports partial, case-insensitive)
      help              - Show this help message
    """);
}

if (args.Length == 0)
{
    ShowHelp();
    return;
}

var command = args[0].ToLower();

switch (command)
{
    case "list":
        HandleList();
        break;
    case "add":
        HandleAdd();
        break;
    case "remove":
        HandleRemove();
        break;
    case "find":
        HandleFind();
        break;
    case "search":
        HandleSearch(args);
        break;
    case "help":
        ShowHelp();
        break;
    default:
        Console.WriteLine("Unknown command.\n");
        ShowHelp();
        break;
}
