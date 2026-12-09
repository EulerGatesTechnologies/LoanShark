

namespace LoanShark.Api.Dtos
{
    public sealed record CreateProfileDto(string Id, string FullName, string OwnerId, ParticipantRole Role, string Region, string Language)
    {

    }
}
