using FluentValidation;
using Library.Application.Features.Admin;
using Library.Application.Features.Auth;
using Library.Application.Features.Books;
using Library.Application.Features.BorrowRequests;
using Library.Application.Features.Catalog;
using Library.Application.Features.Fees;
using Library.Application.Features.Inventory;
using Library.Application.Features.Loans;
using Library.Application.Features.Notifications;
using Library.Application.Features.Readers;
using Library.Application.Features.Reports;
using Library.Application.Features.Reservations;
using Microsoft.Extensions.DependencyInjection;

namespace Library.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IAuthorService, AuthorService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IPublisherService, PublisherService>();
        services.AddScoped<IBookService, BookService>();
        services.AddScoped<ICopyService, CopyService>();
        services.AddScoped<IReaderService, ReaderService>();
        services.AddScoped<IFeeService, FeeService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<ILoanService, LoanService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IBorrowRequestService, BorrowRequestService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IReportService, ReportService>();
        return services;
    }
}
