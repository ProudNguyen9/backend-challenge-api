using AutoMapper;
using BackendChallenge.Api.Models.Dtos.Auth;
using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Profiles;

public class AuthProfile : Profile
{
    public AuthProfile()
    {
        CreateMap<User, UserProfileResponse>()
            .ForMember(
                dest => dest.Roles,
                opt => opt.MapFrom(src => src.UserRoles
                    .Select(userRole => userRole.Role.Name)
                    .Where(roleName => !string.IsNullOrWhiteSpace(roleName))
                    .Distinct()
                    .ToList()));
    }
}
