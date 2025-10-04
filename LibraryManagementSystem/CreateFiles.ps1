# Create all class files
$files = @(
    "Models\Book.cs",
    "Models\Member.cs",
    "Models\Loan.cs",
    "Models\Library.cs",
    "Data\LibraryDbContext.cs",
    "DTOs\BookDtos.cs",
    "DTOs\MemberDtos.cs",
    "DTOs\LoanDtos.cs",
    "Repositories\IRepository.cs",
    "Repositories\Repository.cs",
    "Services\IBookService.cs",
    "Services\BookService.cs",
    "Services\IMemberService.cs",
    "Services\MemberService.cs",
    "Services\ILoanService.cs",
    "Services\LoanService.cs",
    "Controllers\BooksController.cs",
    "Controllers\MembersController.cs",
    "Controllers\LoansController.cs"
)

foreach ($file in $files) {
    New-Item -ItemType File -Path $file -Force | Out-Null
    Write-Host "Created: $file" -ForegroundColor Green
}

Write-Host ""
Write-Host "All 19 files created successfully!" -ForegroundColor Cyan
Write-Host "Now copy and paste the code into each file." -ForegroundColor Yellow