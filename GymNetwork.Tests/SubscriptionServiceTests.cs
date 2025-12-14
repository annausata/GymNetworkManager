using Xunit;
using System;
using System.Collections.Generic;
using GymNetwork.Api.Models;
using GymNetwork.Api.Services;

namespace GymNetwork.Tests
{
    public class SubscriptionServiceTests
    {
        // 1. Перевірка валідації віку
        [Fact]
        public void CreateSubscription_TooYoung_ShouldThrowException()
        {
            // Arrange
            var service = new SubscriptionService();
            var kid = new Member { Age = 10 }; 
            var history = new List<Subscription>();

            // Act & Assert
            var ex = Assert.Throws<ArgumentException>(() =>
                service.CreateSubscription(kid, SubscriptionType.OneDay, history));

            Assert.Contains("12 років", ex.Message);
        }

        // 2. Успішне створення першої підписки (Happy Path)
        [Fact]
        public void CreateSubscription_FirstTime_ShouldStartToday()
        {
            // Arrange
            var service = new SubscriptionService();
            var adult = new Member { Age = 25 };
            var history = new List<Subscription>();

            // Act
            var result = service.CreateSubscription(adult, SubscriptionType.Monthly, history);

            // Assert
            Assert.Equal(DateTime.Now.Date, result.StartDate.Date); // Початок сьогодні
            Assert.Equal(DateTime.Now.AddDays(30).Date, result.EndDate.Date); // Кінець через 30 днів
        }

        // 3. Логіка черги (Stacking) 
        [Fact]
        public void CreateSubscription_WithActive_ShouldStack()
        {
            // Arrange
            var service = new SubscriptionService();
            var adult = new Member { Age = 25 };

            var existingEndDate = DateTime.Now.AddDays(10);

            var history = new List<Subscription>
            {
                new Subscription { EndDate = existingEndDate }
            };

            // Act
            var result = service.CreateSubscription(adult, SubscriptionType.OneDay, history);

            // Assert
            // Нова має початися на наступний день після закінчення існуючої
            Assert.Equal(existingEndDate.AddDays(1).Date, result.StartDate.Date);
        }

        // 4. Оновлення типу 
        [Fact]
        public void UpdateSubscription_ShouldRecalculateEndDate()
        {
            // Arrange
            var service = new SubscriptionService();
            // Ставимо дату в майбутньому, щоб це не вважалося архівом
            var startDate = DateTime.Now.AddDays(1);

            // Створюємо "OneDay" підписку
            var sub = new Subscription
            {
                SubscriptionId = 1,
                Type = SubscriptionType.OneDay,
                StartDate = startDate,
                EndDate = startDate.AddDays(1)
            };
            var history = new List<Subscription> { sub };

            // Act: Змінюємо на Monthly
            service.UpdateSubscriptionType(sub, SubscriptionType.Monthly, history);

            // Assert
            // EndDate має стати +30 днів від старту
            Assert.Equal(startDate.AddDays(30).Date, sub.EndDate.Date);
            Assert.Equal(SubscriptionType.Monthly, sub.Type);
        }

        // 5. Видалення зі зсувом
        [Fact]
        public void DeleteSubscription_ShouldShiftNextSubscription()
        {
            // Arrange
            var service = new SubscriptionService();
            var baseDate = DateTime.Now;


            // Sub1: День 0 -> День 1
            var sub1 = new Subscription
            {
                SubscriptionId = 1,
                Type = SubscriptionType.OneDay,
                StartDate = baseDate,
                EndDate = baseDate.AddDays(1)
            };

            // Sub2: День 2 -> День 3 (Start = Sub1.End + 1)
            var sub2 = new Subscription
            {
                SubscriptionId = 2,
                Type = SubscriptionType.OneDay,
                StartDate = baseDate.AddDays(2),
                EndDate = baseDate.AddDays(3)
            };

            // Sub3: День 4 -> День 5 (Start = Sub2.End + 1)
            var sub3 = new Subscription
            {
                SubscriptionId = 3,
                Type = SubscriptionType.OneDay,
                StartDate = baseDate.AddDays(4),
                EndDate = baseDate.AddDays(5)
            };

            var history = new List<Subscription> { sub1, sub2, sub3 };

            // Act: Видаляємо середню (Sub2)
            service.DeleteSubscription(sub2, history);

            // Assert
            // Sub3 має "підсунутися" до Sub1.
            var expectedStartDate = sub1.EndDate.AddDays(1);
            Assert.Equal(expectedStartDate.Date, sub3.StartDate.Date);
        }

        // 6. Граничне значення: Клієнту рівно 12 років (має пройти)
        [Fact]
        public void CreateSubscription_AgeExactly12_ShouldSucceed()
        {
            // Arrange
            var service = new SubscriptionService();
            var teen = new Member { Age = 12 }; // Граничне значення
            var history = new List<Subscription>();

            // Act
            var result = service.CreateSubscription(teen, SubscriptionType.OneDay, history);

            // Assert
            Assert.NotNull(result); 
        }

        // 6. Граничне значення: Клієнту 11 років (має впасти)
        [Fact]
        public void CreateSubscription_Age11_ShouldThrow()
        {
            var service = new SubscriptionService();
            var kid = new Member { Age = 11 };
            var history = new List<Subscription>();

            Assert.Throws<ArgumentException>(() =>
                service.CreateSubscription(kid, SubscriptionType.OneDay, history));
        }

        // 8. Логіка черги: Прострочена підписка не впливає на нову
        [Fact]
        public void CreateSubscription_WithExpired_ShouldStartToday()
        {
            // Arrange
            var service = new SubscriptionService();
            var adult = new Member { Age = 25 };

            // Підписка закінчилася вчора
            var expiredDate = DateTime.Now.AddDays(-1);
            var history = new List<Subscription>
            {
                new Subscription { EndDate = expiredDate }
            };

            // Act
            var result = service.CreateSubscription(adult, SubscriptionType.OneDay, history);

            // Assert
            // Має початися сьогодні, а не "вчора + 1"
            Assert.Equal(DateTime.Now.Date, result.StartDate.Date);
        }
    }
}