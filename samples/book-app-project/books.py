"""Simple Book collection module.

Defines a Book dataclass to represent a book and a BookCollection class
that manages a list of books persisted to a JSON file (DATA_FILE).
"""

import json
from dataclasses import dataclass, asdict
from typing import List, Optional

DATA_FILE = "data.json"  # JSON file used to persist the book collection


@dataclass
class Book:
    """Data container for a single book.

    Attributes:
        title: Book title.
        author: Book author.
        year: Publication year as integer.
        read: Whether the book has been read (default False).
    """
    title: str
    author: str
    year: int
    read: bool = False


class BookCollection:
    """Manager for a collection of Book objects with JSON persistence.

    Responsibilities:
    - Load book list from DATA_FILE on initialization.
    - Provide methods to add, list, search, mark read, remove, and find by author.
    Changes are persisted to DATA_FILE automatically.
    """
    def __init__(self):
        self.books: List[Book] = []
        self.load_books()

    def load_books(self):
        """Load books from DATA_FILE into self.books.

        If the file does not exist, initialize an empty list.
        If the file contains invalid JSON, print a warning and start with an empty collection.
        """
        try:
            with open(DATA_FILE, "r") as f:
                data = json.load(f)
                self.books = [Book(**b) for b in data]
        except FileNotFoundError:
            self.books = []
        except json.JSONDecodeError:
            print("Warning: data.json is corrupted. Starting with empty collection.")
            self.books = []

    def save_books(self):
        """Persist the in-memory book list to DATA_FILE as formatted JSON."""
        with open(DATA_FILE, "w") as f:
            json.dump([asdict(b) for b in self.books], f, indent=2)

    def add_book(self, title: str, author: str, year: int) -> Book:
        """Create a Book, append it to the collection, persist, and return it."""
        book = Book(title=title, author=author, year=year)
        self.books.append(book)
        self.save_books()
        return book

    def list_books(self) -> List[Book]:
        """Return the list of Book instances currently in memory."""
        return self.books

    def find_book_by_title(self, title: str) -> Optional[Book]:
        """Return the first Book whose title matches (case-insensitive), or None."""
        for book in self.books:
            if book.title.lower() == title.lower():
                return book
        return None

    def mark_as_read(self, title: str) -> bool:
        """Mark the book with matching title as read. Returns True if found and updated."""
        book = self.find_book_by_title(title)
        if book:
            book.read = True
            self.save_books()
            return True
        return False

    def remove_book(self, title: str) -> bool:
        """Remove the book matching title (case-insensitive). Returns True if removed."""
        book = self.find_book_by_title(title)
        if book:
            self.books.remove(book)
            self.save_books()
            return True
        return False

    def find_by_author(self, author: str) -> List[Book]:
        """Find all books by a given author (case-insensitive). Returns a list of matches."""
        return [b for b in self.books if b.author.lower() == author.lower()]
