using System.Security.Claims;
using LoanShark.Api.Entities;
using LoanShark.Api.Matching;
using Microsoft.EntityFrameworkCore;

namespace LoanShark.Api.Endpoints;

public static class LendingOfferEndpoints
{
    private const string MatchNotice =
        "A match is a compatibility preview only. Amounts are based on user-stated offers and are not verified or reserved. It is not underwriting, an affordability assessment, approval, contact, funding, a contract, or a repayment decision.";

    public static void MapLendingOfferEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/lending-offers").WithTags("Lending Offers").RequireAuthorization();

        group.MapPost("/", async (CreateLendingOfferDto request, HttpContext context, LoanSharkDbContext db) =>
        {
            if (!TryGetUserId(context, out var lenderId))
            {
                return Results.Unauthorized();
            }

            if (request.AmountAvailable <= 0 ||
                request.MaximumAnnualInterestRate <= 0 ||
                request.MaximumAnnualInterestRate > LendingPolicy.MaximumStatedAnnualRate ||
                request.MaximumTermDays <= 0 ||
                !IsKnownMatchingValue(request.Region) ||
                !IsKnownMatchingValue(request.Purpose))
            {
                return Results.BadRequest("Provide a positive amount and term, a stated annual rate up to 20%, and region and purpose values of 100 characters or fewer.");
            }

            var lender = await db.Users.FindAsync(lenderId);

            if (lender is null)
            {
                return Results.NotFound("Lender not found.");
            }

            var offer = new LendingOffer
            {
                LenderId = lenderId,
                AmountAvailable = request.AmountAvailable,
                MaximumAnnualInterestRate = request.MaximumAnnualInterestRate,
                MaximumTermDays = request.MaximumTermDays,
                Region = request.Region.Trim(),
                Purpose = request.Purpose.Trim()
            };

            db.LendingOffers.Add(offer);

            await db.SaveChangesAsync();

            return Results.Created($"/api/lending-offers/{offer.Id}", ToDto(offer));
        });

        group.MapGet("/", async (HttpContext context, LoanSharkDbContext db) =>
        {
            if (!TryGetUserId(context, out var lenderId))
            {
                return Results.Unauthorized();
            }

            var offers = await db.LendingOffers
                .Where(offer => offer.LenderId == lenderId)
                .OrderByDescending(offer => offer.CreatedAt)
                .Select(offer => new LendingOfferDto(
                    offer.Id,
                    offer.AmountAvailable,
                    offer.MaximumAnnualInterestRate,
                    offer.MaximumTermDays,
                    offer.Region,
                    offer.Purpose))
                .ToListAsync();

            return Results.Ok(offers);
        });

        group.MapGet("/{id:guid}/matches", async (Guid id, HttpContext context, LoanSharkDbContext db) =>
        {
            if (!TryGetUserId(context, out var lenderId))
            {
                return Results.Unauthorized();
            }

            var offer = await db.LendingOffers
                .FirstOrDefaultAsync(candidate => candidate.Id == id && candidate.LenderId == lenderId);
            if (offer is null)
            {
                return Results.NotFound("Lending offer not found.");
            }

            var requests = await db.LoanRequests
                .Where(request => request.Status == LoanStatus.Pending && request.BorrowerId != lenderId)
                .ToListAsync();

            var matches = new DefaultLendingMatcher()
                .FindMatches(offer, requests)
                .Select(match => new LoanMatchDto(
                    match.LoanRequestId,
                    match.AmountCovered,
                    match.InterestRate,
                    match.TermDays,
                    match.Region,
                    match.Purpose,
                    match.ReasonCodes))
                .ToList();

            return Results.Ok(new LoanMatchResultsDto(MatchNotice, matches));
        });
    }

    private static bool TryGetUserId(HttpContext context, out Guid userId) =>
        Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private static bool IsKnownMatchingValue(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.Trim().Length <= 100 &&
        !string.Equals(value.Trim(), "Unspecified", StringComparison.OrdinalIgnoreCase);

    private static LendingOfferDto ToDto(LendingOffer offer) =>
        new(offer.Id, offer.AmountAvailable, offer.MaximumAnnualInterestRate, offer.MaximumTermDays, offer.Region, offer.Purpose);
}

public sealed record CreateLendingOfferDto(
    decimal AmountAvailable,
    decimal MaximumAnnualInterestRate,
    int MaximumTermDays,
    string Region,
    string Purpose);

public sealed record LendingOfferDto(
    Guid Id,
    decimal AmountAvailable,
    decimal MaximumAnnualInterestRate,
    int MaximumTermDays,
    string Region,
    string Purpose);

public sealed record LoanMatchDto(
    Guid LoanRequestId,
    decimal AmountCovered,
    decimal InterestRate,
    int TermDays,
    string Region,
    string Purpose,
    IReadOnlyList<string> ReasonCodes);

public sealed record LoanMatchResultsDto(string Notice, IReadOnlyList<LoanMatchDto> Matches);
