using System.Windows;
using System.Linq;
using System;
using LibraryManager2026.Data;
using ClosedXML.Excel;
using Microsoft.Win32;

namespace LibraryManager2026
{
    public partial class MainWindow : Window
    {
        private bool _overdueOnly = false;

        public MainWindow()
        {
            InitializeComponent();
            SeedPeopleIfEmpty();
            RefreshPeople();
            RefreshBooks();
        }

        private void RefreshBooks()
        {
            using (var db = new LibraryContext())
            {
                var q = db.Books.AsQueryable();

                if (_overdueOnly)
                {
                    q = q.Where(b => b.IsCheckedOut
                                     && b.CheckedOutDate != null
                                     && DateTime.Today > b.CheckedOutDate.Value.AddDays(14));
                }

                var books = q
                    .Select(b => new
                    {
                        b.BookNumber,
                        b.Title,
                        Author = b.AuthorFirstInitial + " " + b.AuthorLastName,
                        b.Section,
                        Status = b.IsCheckedOut ? "Checked Out" : "Available",
                        CheckedOutTo = b.CheckedOutToId == null
                            ? ""
                            : db.People
                                .Where(p => p.Id == b.CheckedOutToId)
                                .Select(p => p.Name)
                                .FirstOrDefault(),
                        CheckedOutDate = b.CheckedOutDate == null
                            ? ""
                            : b.CheckedOutDate.Value.ToShortDateString(),
                        DueDate = b.CheckedOutDate == null
                            ? ""
                            : b.CheckedOutDate.Value.AddDays(14).ToShortDateString(),
                        Overdue = b.IsCheckedOut && b.CheckedOutDate != null &&
                                  DateTime.Today > b.CheckedOutDate.Value.AddDays(14)
                            ? "YES"
                            : ""
                    })
                    .ToList();

                BooksGrid.ItemsSource = books;
            }
        }

        private void RefreshPeople()
        {
            using (var db = new LibraryContext())
            {
                var people = db.People
                    .OrderBy(p => p.Name)
                    .ToList();

                people.Insert(0, new Person { Id = 0, Name = "-- Select Person --" });

                PersonCombo.ItemsSource = people;
                PersonCombo.SelectedIndex = 0;
            }
        }

        private void SeedPeopleIfEmpty()
        {
            using (var db = new LibraryContext())
            {
                if (!db.People.Any())
                {
                    db.People.Add(new Person { Name = "John Doe", Number = "1001" });
                    db.People.Add(new Person { Name = "Mike Smith", Number = "1002" });
                    db.People.Add(new Person { Name = "Dave Johnson", Number = "1003" });
                    db.SaveChanges();
                }
            }
        }

        private void ClearBookDisplay()
        {
            TitleText.Text = "";
            AuthorText.Text = "";
            StatusText.Text = "";
        }

        private void ShowMessage(string msg)
        {
            MessageText.Text = msg;
        }

        private void CheckoutBtn_Click(object sender, RoutedEventArgs e)
        {
            var bookNum = BookNumberBox.Text?.Trim().ToUpperInvariant();
            var person = PersonCombo.SelectedItem as Person;

            if (string.IsNullOrWhiteSpace(bookNum))
            {
                ShowMessage("Enter a book number.");
                return;
            }

            if (person == null || person.Id == 0)
            {
                ShowMessage("Select a person.");
                return;
            }

            using (var db = new LibraryContext())
            {
                var book = db.Books
                    .FirstOrDefault(b => b.BookNumber.ToUpper() == bookNum);

                if (book == null)
                {
                    ClearBookDisplay();
                    ShowMessage($"Book not found: {bookNum}");
                    return;
                }

                TitleText.Text = book.Title;
                AuthorText.Text = $"{book.AuthorFirstInitial} {book.AuthorLastName}";

                if (book.IsCheckedOut)
                {
                    StatusText.Text = "Checked Out";
                    ShowMessage("Already checked out.");
                    return;
                }

                book.IsCheckedOut = true;
                book.CheckedOutToId = person.Id;
                book.CheckedOutDate = DateTime.Today;

                db.SaveChanges();
            }

            RefreshBooks();
            ClearBtn_Click(null, null);
        }

        private void ReturnBtn_Click(object sender, RoutedEventArgs e)
        {
            var bookNum = BookNumberBox.Text?.Trim().ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(bookNum))
            {
                ShowMessage("Enter a book number.");
                return;
            }

            using (var db = new LibraryContext())
            {
                var book = db.Books
                    .FirstOrDefault(b => b.BookNumber.ToUpper() == bookNum);

                if (book == null)
                {
                    ClearBookDisplay();
                    ShowMessage("Book not found.");
                    return;
                }

                TitleText.Text = book.Title;
                AuthorText.Text = $"{book.AuthorFirstInitial} {book.AuthorLastName}";

                if (!book.IsCheckedOut)
                {
                    StatusText.Text = "Available";
                    ShowMessage("Book already available.");
                    return;
                }

                book.IsCheckedOut = false;
                book.CheckedOutToId = null;
                book.CheckedOutDate = null;

                db.SaveChanges();
            }

            RefreshBooks();
            ClearBtn_Click(null, null);
        }

        private void AddPersonBtn_Click(object sender, RoutedEventArgs e)
        {
            string name = Microsoft.VisualBasic.Interaction.InputBox(
                "Enter person's name:",
                "Add Person",
                "");

            if (string.IsNullOrWhiteSpace(name))
                return;

            using (var db = new LibraryContext())
            {
                db.People.Add(new Person
                {
                    Name = name.Trim(),
                    Number = Guid.NewGuid().ToString().Substring(0, 6)
                });

                db.SaveChanges();
            }

            RefreshPeople();
        }

        private void OverdueOnlyToggle_Changed(object sender, RoutedEventArgs e)
        {
            _overdueOnly = OverdueOnlyToggle.IsChecked == true;
            RefreshBooks();
        }

        private void ClearBtn_Click(object sender, RoutedEventArgs e)
        {
            BookNumberBox.Text = "";
            ClearBookDisplay();
            MessageText.Text = "";

            if (PersonCombo.Items.Count > 0)
                PersonCombo.SelectedIndex = 0;

            BookNumberBox.Focus();
        }

        private void AddBookBtn_Click(object sender, RoutedEventArgs e)
        {
            string bookNum = Microsoft.VisualBasic.Interaction.InputBox("Book number:", "Add Book", "");
            if (string.IsNullOrWhiteSpace(bookNum)) return;

            bookNum = bookNum.Trim().ToUpperInvariant();

            string title = Microsoft.VisualBasic.Interaction.InputBox("Title:", "Add Book", "");
            if (string.IsNullOrWhiteSpace(title)) return;

            string authorLast = Microsoft.VisualBasic.Interaction.InputBox("Author last name:", "Add Book", "");
            if (string.IsNullOrWhiteSpace(authorLast)) return;

            string authorFirstInitial = Microsoft.VisualBasic.Interaction.InputBox("Author first initial:", "Add Book", "");
            if (string.IsNullOrWhiteSpace(authorFirstInitial)) authorFirstInitial = "?";

            string section = Microsoft.VisualBasic.Interaction.InputBox("Section:", "Add Book", "");
            if (string.IsNullOrWhiteSpace(section)) section = "";

            using (var db = new LibraryContext())
            {
                if (db.Books.Any(b => b.BookNumber.ToUpper() == bookNum))
                {
                    ShowMessage("Book number already exists.");
                    return;
                }

                db.Books.Add(new Book
                {
                    BookNumber = bookNum,
                    Title = title.Trim(),
                    AuthorLastName = authorLast.Trim(),
                    AuthorFirstInitial = authorFirstInitial.Trim(),
                    Section = section.Trim(),
                    IsCheckedOut = false
                });

                db.SaveChanges();
            }

            RefreshBooks();
            ShowMessage("Book added.");
        }

        private void BookNumberBox_LostFocus(object sender, RoutedEventArgs e)
        {
            LookupBook();
        }

        private void LookupBook()
        {
            string bookNum = BookNumberBox.Text?.Trim().ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(bookNum))
            {
                ClearBookDisplay();
                return;
            }

            using (var db = new LibraryContext())
            {
                var book = db.Books
                    .FirstOrDefault(b => b.BookNumber.ToUpper() == bookNum);

                if (book == null)
                {
                    ClearBookDisplay();
                    ShowMessage("Book not found.");
                    return;
                }

                TitleText.Text = book.Title;
                AuthorText.Text = $"{book.AuthorFirstInitial} {book.AuthorLastName}";
                StatusText.Text = book.IsCheckedOut ? "Checked Out" : "Available";
                ShowMessage("");
            }
        }

        private (string initials, string lastName) ParseAuthor(string rawAuthor)
        {
            if (string.IsNullOrWhiteSpace(rawAuthor))
                return ("", "");

            rawAuthor = rawAuthor
                .Replace("Dr.", "", StringComparison.OrdinalIgnoreCase)
                .Replace("M.D.", "", StringComparison.OrdinalIgnoreCase)
                .Trim();

            var parts = rawAuthor.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 1)
                return (parts[0], "");

            var lastName = parts.Last();
            var initials = string.Join(" ", parts.Take(parts.Length - 1));

            return (initials, lastName);
        }

        private string ExtractSection(string bookNum)
        {
            if (string.IsNullOrWhiteSpace(bookNum))
                return "";

            var dashIndex = bookNum.IndexOf("-");
            if (dashIndex <= 0)
                return "";

            return bookNum.Substring(0, dashIndex);
        }

        private void ImportExcelBtn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog();
            dialog.Filter = "Excel Files (*.xlsx;*.xlsm)|*.xlsx;*.xlsm";

            if (dialog.ShowDialog() != true)
                return;

            using (var workbook = new XLWorkbook(dialog.FileName))
            using (var db = new LibraryContext())
            {
                foreach (var sheet in workbook.Worksheets)
                {
                    var rows = sheet.RangeUsed()?.RowsUsed().Skip(1); // skip header row
                    if (rows == null) continue;

                    foreach (var row in rows)
                    {
                        string bookNum = row.Cell(1).GetString().Trim().ToUpperInvariant();
                        string title = row.Cell(2).GetString().Trim();
                        string authorRaw = row.Cell(3).GetString().Trim();

                        if (string.IsNullOrWhiteSpace(bookNum))
                            continue;

                        // Prevent duplicates
                        if (db.Books.Any(b => b.BookNumber == bookNum))
                            continue;

                        var parsed = ParseAuthor(authorRaw);

                        db.Books.Add(new Book
                        {
                            BookNumber = bookNum,
                            Title = title,
                            AuthorFirstInitial = parsed.initials,
                            AuthorLastName = parsed.lastName,
                            Section = ExtractSection(bookNum),
                            IsCheckedOut = false
                        });
                    }
                }

                db.SaveChanges();
            }

            RefreshBooks();
            ShowMessage("Excel import complete.");
        }
    }
}