namespace LoanShark.Core.Entities
{
    public sealed record PersonProfile(
        string Id,
        string OwnerId,
        string FullName,
        ParticipantRole Role,
        string Region,
        string Language);
}
