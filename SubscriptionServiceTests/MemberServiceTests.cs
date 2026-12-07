using Moq;
using Subscription_Service.Models;
using Subscription_Service.Services;
using Subscription_Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SubscriptionServiceTests
{
    public class MemberServiceTests
    {
        private readonly Mock<IMemberRepository> _repo = new();
        private readonly Mock<IPaymentService> _payment = new();
        private readonly Mock<INotificationService> _notify = new();

        /// <summary>
        /// 1. [Theory] / [InlineData] — перевірка статусу активності для різних користувачів.
        /// </summary>
        [Theory]
        [InlineData(1, true)]
        [InlineData(2, false)]
        public void IsActive_DifferentMembers_ReturnsExpectedStatus(int id, bool expected)
        {
            // Arrange
            var service = new MemberService(_repo.Object);
            _repo.Setup(r => r.GetById(id)).Returns(new Member { Id = id, IsActive = expected });

            // Act
            var result = service.IsActive(id);

            // Assert
            Assert.Equal(expected, result);
        }

        /// <summary>
        /// 2. Assert.Equal — перевірка точного значення імені знайденого користувача.
        /// </summary>
        [Fact]
        public void GetMember_ExistingId_ReturnsExactName()
        {
            // Arrange
            var service = new MemberService(_repo.Object);
            _repo.Setup(r => r.GetById(1)).Returns(new Member { Id = 1, Name = "Олена" });

            // Act
            var result = service.GetMember(1);

            // Assert
            Assert.Equal("Олена", result?.Name);
        }

        /// <summary>
        /// 3. Assert.NotEqual — перевірка, що повертається користувач із правильним ID (не іншим).
        /// </summary>
        [Fact]
        public void GetMember_ExistingId_ReturnsNotWrongId()
        {
            // Arrange
            var service = new MemberService(_repo.Object);
            _repo.Setup(r => r.GetById(1)).Returns(new Member { Id = 1, Name = "Олена" });

            // Act
            var result = service.GetMember(1);

            // Assert
            Assert.NotEqual(2, result?.Id);
        }

        /// <summary>
        /// 4. Assert.Null — перевірка, що метод повертає null, якщо користувача не знайдено.
        /// </summary>
        [Fact]
        public void GetMember_NonExistingId_ReturnsNull()
        {
            // Arrange
            var service = new MemberService(_repo.Object);
            _repo.Setup(r => r.GetById(99)).Returns((Member?)null);

            // Act
            var result = service.GetMember(99);

            // Assert
            Assert.Null(result);
        }
    }
}
