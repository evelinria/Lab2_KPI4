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
        /// 7. Assert.Throws — перевірка винятку ArgumentException, якщо користувача не існує.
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
        /// 8. Verify() — перевірка факту виклику методу відправки сповіщення.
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
        /// 9. Verify(..., Times.Never) — перевірка, що оновлення в БД не викликається при невдалій оплаті.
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
        /// 10. Verify(..., Times.Exactly(n)) та It.IsAny() — перевірка точної кількості оновлень для прострочених підписок.
        /// </summary>
        [Fact]
        public void DeactivateExpiredMembers_OneExpiredMember_UpdatesExactlyOnce()
        {
            // Arrange
            var service = new SubscriptionService(_repo.Object, _payment.Object, _notify.Object);
            var members = new List<Member>
            {
                new Member { Id = 1, IsActive = true, SubscriptionEnd = DateTime.Now.AddDays(-1) },
                new Member { Id = 2, IsActive = true, SubscriptionEnd = DateTime.Now.AddDays(5) }
            };
            _repo.Setup(r => r.GetAll()).Returns(members);

            // Act
            service.DeactivateExpiredMembers();

            // Assert
            _repo.Verify(r => r.Update(It.IsAny<Member>()), Times.Exactly(1));
        }
    }
}