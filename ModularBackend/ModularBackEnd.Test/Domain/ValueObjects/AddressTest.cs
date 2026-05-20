using ModularBackend.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Text;

namespace ModularBackEnd.Test.Domain.ValueObjects
{
    public class AddressTests
    {
        [Theory]
        // Casos para Street
        [InlineData(null, "Anytown", "12345", "CA")]
        [InlineData("", "Anytown", "12345", "CA")]
        [InlineData("   ", "Anytown", "12345", "CA")]
        // Casos para City
        [InlineData("Main St", null, "12345", "CA")]
        [InlineData("Main St", "", "12345", "CA")]
        // Casos para PostalCode
        [InlineData("Main St", "Anytown", null, "CA")]
        [InlineData("Main St", "Anytown", "", "CA")]
        // Casos para Country
        [InlineData("Main St", "Anytown", "12345", null)]
        [InlineData("Main St", "Anytown", "12345", "")]
        public void Constructor_WhenParametersAreInvalid_ShouldThrowArgumentException(
            string street, string city, string postalCode, string country)
        {
            // Arrange & Act
            // Definimos la acción que debería fallar
            Action act = () => new Address(street, city, postalCode, country);

            // Assert
            // Verificamos que se lance ArgumentException
            Assert.Throws<ArgumentException>(act);
        }

        [Fact]
        public void Constructor_WhenParametersAreValid_ShouldCreateInstance()
        {
            // Arrange
            string street = "Calle Falsa 123";
            string city = "Springfield";
            string zip = "62704";
            string country = "USA";

            // Act
            var address = new Address(street, city, zip, country);

            // Assert
            Assert.Equal(street, address.Street);
            Assert.Equal(city, address.City);
            Assert.Equal(zip, address.PostalCode);
            Assert.Equal(country, address.Country);
        }
    }
}
