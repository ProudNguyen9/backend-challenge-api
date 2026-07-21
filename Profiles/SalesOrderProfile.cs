using AutoMapper;
using BackendChallenge.Api.Models.Dtos.SalesOrders;
using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Profiles;

public class SalesOrderProfile : Profile
{
    public SalesOrderProfile()
    {
        CreateMap<SalesOrderItem, SalesOrderItemResponse>()
            .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name));

        CreateMap<SalesOrder, SalesOrderResponse>()
            .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.Customer.Name));
    }
}
