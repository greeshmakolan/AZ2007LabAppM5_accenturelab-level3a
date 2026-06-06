using Library.ApplicationCore;
using Library.ApplicationCore.Entities;

namespace Library.Infrastructure.Data;

public class JsonLoanRepository : ILoanRepository
{
    private readonly JsonData _jsonData;

    public JsonLoanRepository(JsonData jsonData)
    {
        _jsonData = jsonData;
    }

    public async Task<Loan?> GetLoan(int id)
    {
        await _jsonData.EnsureDataLoaded();

        return _jsonData.Loans!
            .Where(loan => loan.Id == id)
            .Select(loan => _jsonData.GetPopulatedLoan(loan))
            .FirstOrDefault();
    }

    public async Task UpdateLoan(Loan loan)
    {
        var existingLoan = _jsonData.Loans!
            .Select((currentLoan, index) => new { currentLoan, index })
            .FirstOrDefault(x => x.currentLoan.Id == loan.Id);

        if (existingLoan != null)
        {
            _jsonData.Loans![existingLoan.index] = new Loan
            {
                Id = loan.Id,
                BookItemId = loan.BookItemId,
                PatronId = loan.PatronId,
                LoanDate = loan.LoanDate,
                DueDate = loan.DueDate,
                ReturnDate = loan.ReturnDate
            };

            await _jsonData.SaveLoans(_jsonData.Loans!);

            await _jsonData.LoadData();
        }
    }
}