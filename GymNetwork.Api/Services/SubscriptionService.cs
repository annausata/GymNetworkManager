using System;
using System.Collections.Generic;
using System.Linq;
using GymNetwork.Api.Models;

namespace GymNetwork.Api.Services
{
    public class SubscriptionService
    {
        private int GetDurationInDays(SubscriptionType type)
        {
            return type switch
            {
                SubscriptionType.OneDay => 1,
                SubscriptionType.Monthly => 30,
                SubscriptionType.Yearly => 365,
                _ => 0
            };
        }

        public Subscription CreateSubscription(Member member, SubscriptionType type, IEnumerable<Subscription> existingSubscriptions)
        {
            if (member.Age < 12)
            {
                throw new ArgumentException("Вік клієнта недостатній для самостійних тренувань (мінімум 12 років).");
            }

            int duration = GetDurationInDays(type);
            DateTime startDate;

            var activeQueue = existingSubscriptions
                .Where(s => s.EndDate.Date >= DateTime.Now.Date)
                .OrderBy(s => s.EndDate)
                .ToList();

            if (activeQueue.Any())
            {
                startDate = activeQueue.Last().EndDate.AddDays(1);
            }
            else
            {
                
                startDate = DateTime.Now;
            }

            return new Subscription
            {
                MemberId = member.MemberId,
                Type = type,
                StartDate = startDate,
                EndDate = startDate.AddDays(duration)
            };
        }

        public void UpdateSubscriptionType(Subscription targetSub, SubscriptionType newType, List<Subscription> allMemberSubscriptions)
        {
            if (targetSub.EndDate < DateTime.Now)
                throw new InvalidOperationException("Неможливо редагувати архівні підписки.");

            targetSub.Type = newType;

            int newDuration = GetDurationInDays(newType);
            targetSub.EndDate = targetSub.StartDate.AddDays(newDuration);

            RecalculateQueue(targetSub, allMemberSubscriptions);
        }

        public void DeleteSubscription(Subscription targetSub, List<Subscription> allMemberSubscriptions)
        {
            if (targetSub.EndDate < DateTime.Now)
                throw new InvalidOperationException("Неможливо видаляти архівні підписки.");

            allMemberSubscriptions.Remove(targetSub);

            var previousSub = allMemberSubscriptions
                .Where(s => s.EndDate < targetSub.StartDate)
                .OrderBy(s => s.EndDate)
                .LastOrDefault();
            DateTime anchorDate = previousSub != null ? previousSub.EndDate : DateTime.Now.AddDays(-1);

            if (anchorDate < DateTime.Now.AddDays(-1))
            {
                anchorDate = DateTime.Now.AddDays(-1);
            }

            var futureSubscriptions = allMemberSubscriptions
                .Where(s => s.StartDate > targetSub.StartDate) 
                .OrderBy(s => s.StartDate)
                .ToList();

            DateTime currentAnchor = anchorDate;

            foreach (var sub in futureSubscriptions)
            {
                sub.StartDate = currentAnchor.AddDays(1);

                sub.EndDate = sub.StartDate.AddDays(GetDurationInDays(sub.Type));

                currentAnchor = sub.EndDate;
            }
        }

        private void RecalculateQueue(Subscription currentSub, List<Subscription> allSubscriptions)
        {
            var nextSub = allSubscriptions
                .FirstOrDefault(s => s.StartDate > currentSub.StartDate && s.SubscriptionId != currentSub.SubscriptionId);

            if (nextSub != null)
            {
                nextSub.StartDate = currentSub.EndDate.AddDays(1);
                nextSub.EndDate = nextSub.StartDate.AddDays(GetDurationInDays(nextSub.Type));

                RecalculateQueue(nextSub, allSubscriptions);
            }
        }
    }
}