using System;

namespace GymNetwork.Api.Models
{
    public class Subscription
    {
        public int SubscriptionId { get; set; }
        public int MemberId { get; set; }
        public SubscriptionType Type { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
    }
}