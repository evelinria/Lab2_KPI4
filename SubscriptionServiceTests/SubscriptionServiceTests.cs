using Moq;
using Subscription_Service.Models;
using Subscription_Service.Services;
using Subscription_Service.Services.Interfaces;

namespace SubscriptionServiceTests
{
    public class SubscriptionServiceTests
    {
        private readonly Mock<IMemberRepository> _repo = new();
        private readonly Mock<IPaymentService> _payment = new();
        private readonly Mock<INotificationService> _notify = new();

        /// <summary>
        /// 5. Assert.True - перевірка повернення true при успішному продовженні підписки.
        /// </summary>
        [Fact]
        public void RenewSubscription_ValidData_ReturnsTrue()
        {
            // Arrange
            var service = new SubscriptionService(_repo.Object, _payment.Object, _notify.Object);
            _repo.Setup(r => r.GetById(1)).Returns(new Member { Id = 1 });
            _payment.Setup(p => p.VerifyPayment(1, 100m)).Returns(true);

            // Act
            var result = service.RenewSubscription(1, 100m, 30);

            // Assert
            Assert.True(result);
        }

        /// <summary>
        /// 6. Assert.False — перевірка повернення false, якщо платіж не пройшов.
        /// </summary>
        [Fact]
        public void RenewSubscription_PaymentFailed_ReturnsFalse()
        {
            // Arrange
            var service = new SubscriptionService(_repo.Object, _payment.Object, _notify.Object);
            _repo.Setup(r => r.GetById(1)).Returns(new Member { Id = 1 });
            _payment.Setup(p => p.VerifyPayment(1, 100m)).Returns(false);

            // Act
            var result = service.RenewSubscription(1, 100m, 30);

            // Assert
            Assert.False(result);
        }

        /// <summary>
        /// 7. Assert.Throws — перевірка винятку, якщо користувача не існує.
        /// </summary>
        [Fact]
        public void RenewSubscription_MemberNotFound_ThrowsArgumentException()
        {
            // Arrange
            var service = new SubscriptionService(_repo.Object, _payment.Object, _notify.Object);
            _repo.Setup(r => r.GetById(1)).Returns((Member?)null);

            // Act & Assert
            Assert.Throws<ArgumentException>(() => service.RenewSubscription(1, 100m, 30));
        }
        /// <summary>
        /// 8. Assert.False — перевірка, що підписка не продовжується, якщо платіжний сервіс відхиляє суму, меншу або рівну 0.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(-50)]
        public void RenewSubscription_InvalidAmountRejected_ReturnsFalse(decimal invalidAmount)
        {
            // Arrange
            var service = new SubscriptionService(_repo.Object, _payment.Object, _notify.Object);
            _repo.Setup(r => r.GetById(1)).Returns(new Member { Id = 1 });
            _payment.Setup(p => p.VerifyPayment(1, invalidAmount)).Returns(false);

            // Act
            var result = service.RenewSubscription(1, invalidAmount, 30);

            // Assert
            Assert.False(result);
            _repo.Verify(r => r.Update(It.IsAny<Member>()), Times.Never);
        }

        /// <summary>
        /// 9. Assert.True — перевірка, що сервіс не відхиляє кількість днів, меншу або рівну 0.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(-10)]
        public void RenewSubscription_InvalidDays_IsNotRejected(int invalidDays)
        {
            // Arrange
            var service = new SubscriptionService(_repo.Object, _payment.Object, _notify.Object);
            var member = new Member { Id = 1 };
            _repo.Setup(r => r.GetById(1)).Returns(member);
            _payment.Setup(p => p.VerifyPayment(1, 100m)).Returns(true);

            // Act
            var result = service.RenewSubscription(1, 100m, invalidDays);

            // Assert
            Assert.True(result);
            Assert.True(member.SubscriptionEnd <= DateTime.Now);
        }

        /// <summary>
        /// 10. Verify() — перевірка виклику методу відправки сповіщення.
        /// </summary>
        [Fact]
        public void RenewSubscription_Success_CallsSendNotification()
        {
            // Arrange
            var service = new SubscriptionService(_repo.Object, _payment.Object, _notify.Object);
            _repo.Setup(r => r.GetById(1)).Returns(new Member { Id = 1 });
            _payment.Setup(p => p.VerifyPayment(1, 100m)).Returns(true);

            // Act
            service.RenewSubscription(1, 100m, 30);

            // Assert
            _notify.Verify(n => n.SendNotification("Subscription renewed!", 1));
        }

        /// <summary>
        /// 11. Verify(..., Times.Never) — перевірка, що оновлення в БД не викликається при невдалій оплаті.
        /// </summary>
        [Fact]
        public void RenewSubscription_PaymentFailed_NeverUpdatesRepository()
        {
            // Arrange
            var service = new SubscriptionService(_repo.Object, _payment.Object, _notify.Object);
            var member = new Member { Id = 1 };
            _repo.Setup(r => r.GetById(1)).Returns(member);
            _payment.Setup(p => p.VerifyPayment(1, 100m)).Returns(false);

            // Act
            service.RenewSubscription(1, 100m, 30);

            // Assert
            _repo.Verify(r => r.Update(member), Times.Never);
        }

        /// <summary>
        /// 12. Verify(..., Times.Exactly(1)) — перевірка, що метод Update викликається рівно 1 раз для одного простроченого користувача.
        /// </summary>
        [Fact]
        public void DeactivateExpiredMembers_OneExpiredMember_UpdatesExactlyOnce()
        {
            // Arrange
            var service = new SubscriptionService(_repo.Object, _payment.Object, _notify.Object);
            var expiredMember = new Member { Id = 1, IsActive = true, SubscriptionEnd = DateTime.Now.AddDays(-1) };
            _repo.Setup(r => r.GetAll()).Returns(new List<Member> { expiredMember });

            // Act
            service.DeactivateExpiredMembers();

            // Assert
            _repo.Verify(r => r.Update(It.IsAny<Member>()), Times.Exactly(1));
        }

        /// <summary>
        /// 13. It.Is(predicate) — перевірка, що простроченому користувачу встановлюється IsActive = false.
        /// </summary>
        [Fact]
        public void DeactivateExpiredMembers_ExpiredMember_SetsIsActiveFalse()
        {
            // Arrange
            var service = new SubscriptionService(_repo.Object, _payment.Object, _notify.Object);
            var expiredMember = new Member { Id = 1, IsActive = true, SubscriptionEnd = DateTime.Now.AddDays(-1) };
            _repo.Setup(r => r.GetAll()).Returns(new List<Member> { expiredMember });

            // Act
            service.DeactivateExpiredMembers();

            // Assert
            _repo.Verify(r => r.Update(It.Is<Member>(m => m.Id == 1 && m.IsActive == false)));
        }

        /// <summary>
        /// 14. Verify(..., Times.Never) — перевірка, що активний користувач не деактивується і не оновлюється.
        /// </summary>
        [Fact]
        public void DeactivateExpiredMembers_ActiveMember_DoesNotUpdate()
        {
            // Arrange
            var service = new SubscriptionService(_repo.Object, _payment.Object, _notify.Object);
            var activeMember = new Member { Id = 2, IsActive = true, SubscriptionEnd = DateTime.Now.AddDays(5) };
            _repo.Setup(r => r.GetAll()).Returns(new List<Member> { activeMember });

            // Act
            service.DeactivateExpiredMembers();

            // Assert
            _repo.Verify(r => r.Update(activeMember), Times.Never);
        }
    }
}