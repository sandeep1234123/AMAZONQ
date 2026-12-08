using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;

namespace Providers.Repository.Data.Mapper
{
    public class OnboardingProfile : Profile
    {
        public OnboardingProfile()
        {
            // Onboarding → Consumer
            CreateMap<OnboardingRequest, Consumer>()
                .ForMember(dest => dest.KNo, opt => opt.MapFrom(src => src.AccountNo))
                .ForMember(dest => dest.ConsumerName, opt => opt.MapFrom(src => src.ConsumerName))
                .ForMember(dest => dest.Mobile, opt => opt.MapFrom(src => src.MobileNumber))
                .ForMember(dest => dest.EmailId, opt => opt.MapFrom(src => src.EmailAddress))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.PostalAddress));

            // Onboarding → Meter
            CreateMap<OnboardingRequest, Meter>()
                .ForMember(dest => dest.MeterNumber, opt => opt.MapFrom(src => src.MeterNumber))
                .ForMember(dest => dest.Phase, opt => opt.MapFrom(src => src.MeterPhase))
                .ForMember(dest => dest.MultiplicationFactor, opt => opt.MapFrom(src => src.MultiplyingFactor))
                .ForMember(dest => dest.CTWC, opt => opt.MapFrom(src => src.MeterType))
                .ForMember(dest => dest.MeteringMode, opt => opt.MapFrom(src => src.NetMetering))
                .ForMember(dest => dest.PaymentMode, opt => opt.MapFrom(src => src.ConsumerType)
               );

            // Onboarding → MeterInstallation
            CreateMap<OnboardingRequest, MeterInstallation>()
                .ForMember(dest => dest.ConsumerNumber, opt => opt.MapFrom(src => src.AccountNo))
                .ForMember(dest => dest.MeterNumber, opt => opt.MapFrom(src => src.MeterNumber))
                .ForMember(dest => dest.MF, opt => opt.MapFrom(src => src.MultiplyingFactor))
                .ForMember(dest => dest.InstallationAddress, opt => opt.MapFrom(src => src.PostalAddress))
                .ForMember(dest => dest.InstallationType, opt => opt.MapFrom(src => src.MeterType)
                );
        }
    }
}
