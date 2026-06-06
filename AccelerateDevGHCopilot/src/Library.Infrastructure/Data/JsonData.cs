using System.Text.Json;
using Library.ApplicationCore.Entities;
using Microsoft.Extensions.Configuration;

namespace Library.Infrastructure.Data;

public class JsonData
{
    public List<Author>? Authors { get; set; }
    public List<Book>? Books { get; set; }
    public List<BookItem>? BookItems { get; set; }
    public List<Patron>? Patrons { get; set; }
    public List<Loan>? Loans { get; set; }

    private readonly string _authorsPath;
    private readonly string _booksPath;
    private readonly string _bookItemsPath;
    private readonly string _patronsPath;
    private readonly string _loansPath;

    public JsonData(IConfiguration configuration)
    {
        var section = configuration.GetSection("JsonPaths");
        _authorsPath = section["Authors"] ?? Path.Combine("Json", "Authors.json");
        _booksPath = section["Books"] ?? Path.Combine("Json", "Books.json");
        _bookItemsPath = section["BookItems"] ?? Path.Combine("Json", "BookItems.json");
        _patronsPath = section["Patrons"] ?? Path.Combine("Json", "Patrons.json");
        _loansPath = section["Loans"] ?? Path.Combine("Json", "Loans.json");
    }

    public async Task EnsureDataLoaded()
    {
        if (Patrons == null)
        {
            await LoadData();
        }
    }

    public async Task LoadData()
    {
        Authors = await LoadJson<List<Author>>(_authorsPath);
        Books = await LoadJson<List<Book>>(_booksPath);
        BookItems = await LoadJson<List<BookItem>>(_bookItemsPath);
        Patrons = await LoadJson<List<Patron>>(_patronsPath);
        Loans = await LoadJson<List<Loan>>(_loansPath);
    }

    public async Task SaveLoans(IEnumerable<Loan> loans)
    {
        List<Loan> loanList = new List<Loan>();
        foreach (var l in loans)
        {
            Loan loan = new Loan
            {
                // making sure only a subset of properties is set and saved
                Id = l.Id,
                BookItemId = l.BookItemId,
                PatronId = l.PatronId,
                LoanDate = l.LoanDate,
                DueDate = l.DueDate,
                ReturnDate = l.ReturnDate
            };
            loanList.Add(loan);
        }
        await SaveJson(_loansPath, loanList);
    }

    public async Task SavePatrons(IEnumerable<Patron> patrons)
    {
        await SaveJson(_patronsPath, patrons.Select(p => new Patron
        {
            Id = p.Id,
            Name = p.Name,
            MembershipStart = p.MembershipStart,
            MembershipEnd = p.MembershipEnd,
            ImageName = p.ImageName,
        }).ToList());
    }

    private async Task SaveJson<T>(string filePath, T data)
    {
        using (FileStream jsonStream = File.Create(filePath))
        {
            await JsonSerializer.SerializeAsync(jsonStream, data);
        }
    }

    public List<Patron> GetPopulatedPatrons(IEnumerable<Patron> patrons)
    {
        List<Patron> populated = new List<Patron>();
        foreach (Patron patron in patrons)
        {
            populated.Add(GetPopulatedPatron(patron));
        }
        return populated;
    }

    public Patron GetPopulatedPatron(Patron p)
    {
        Patron populated = new Patron
        {
            Id = p.Id,
            Name = p.Name,
            ImageName = p.ImageName,
            MembershipStart = p.MembershipStart,
            MembershipEnd = p.MembershipEnd,
            Loans = new List<Loan>()
        };

        foreach (Loan loan in Loans!)
        {
            if (loan.PatronId == p.Id)
            {
                populated.Loans.Add(GetPopulatedLoan(loan));
            }
        }

        return populated;
    }

    public Loan GetPopulatedLoan(Loan l)
    {
        return Loans!
            .Where(loan => loan.Id == l.Id)
            .Select(loan => new Loan
            {
                Id = loan.Id,
                BookItemId = loan.BookItemId,
                PatronId = loan.PatronId,
                LoanDate = loan.LoanDate,
                DueDate = loan.DueDate,
                ReturnDate = loan.ReturnDate,
                BookItem = GetPopulatedBookItem(BookItems!.Single(bi => bi.Id == loan.BookItemId)),
                Patron = Patrons!
                    .Where(p => p.Id == loan.PatronId)
                    .Select(p => new Patron
                    {
                        Id = p.Id,
                        Name = p.Name,
                        ImageName = p.ImageName,
                        MembershipStart = p.MembershipStart,
                        MembershipEnd = p.MembershipEnd,
                        Loans = new List<Loan>()
                    })
                    .Single()
            })
            .Single();
    }

    public BookItem GetPopulatedBookItem(BookItem bi)
    {
        return BookItems!
            .Where(item => item.Id == bi.Id)
            .Select(item => new BookItem
            {
                Id = item.Id,
                BookId = item.BookId,
                AcquisitionDate = item.AcquisitionDate,
                Condition = item.Condition,
                Book = GetPopulatedBook(Books!.Single(b => b.Id == item.BookId))
            })
            .Single();
    }

    public Book GetPopulatedBook(Book b)
    {
        return Books!
            .Where(book => book.Id == b.Id)
            .Select(book => new Book
            {
                Id = book.Id,
                Title = book.Title,
                AuthorId = book.AuthorId,
                Genre = book.Genre,
                ISBN = book.ISBN,
                ImageName = book.ImageName,
                Author = Authors!
                    .Where(a => a.Id == book.AuthorId)
                    .Select(a => new Author
                    {
                        Id = a.Id,
                        Name = a.Name
                    })
                    .First()
            })
            .Single();
    }

    private async Task<T?> LoadJson<T>(string filePath)
    {
        using (FileStream jsonStream = File.OpenRead(filePath))
        {
            return await JsonSerializer.DeserializeAsync<T>(jsonStream);
        }
    }

}
