using System;

namespace GymNetwork.Api.Models
{
    public class GymCreateDto
    {
        public object? Name { get; set; }
        public object? Address { get; set; }
    }

    public class MemberCreateDto
    {
        public object? GymId { get; set; }
        public object? Age { get; set; }
        public object? FirstName { get; set; }
        public object? LastName { get; set; }
        public object? Email { get; set; }
        public object? Phone { get; set; }
    }

    public class SubscriptionCreateDto
    {
        public object? Type { get; set; }
    }
}