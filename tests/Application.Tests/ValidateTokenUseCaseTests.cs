using KeycloakAuthService.Application.DTOs;
using KeycloakAuthService.Application.Interfaces;
using KeycloakAuthService.Application.UseCases;
using KeycloakAuthService.Domain.Common;
using Moq;
using Xunit;

namespace Application.Tests;

public sealed class ValidateTokenUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_ReturnsSuccess_WhenAuthServiceSucceeds()
    {
        // Arrange
        var token = "valid-token";
        var request = new TokenRequestDto { AccessToken = token };

        var expectedUser = new AuthUserDto
        {
            Id = "123",
            Username = "john.doe",
            Email = "john.doe@example.com",
            Roles = new[] { "user" }
        };

        var authServiceMock = new Mock<IAuthService>();
        authServiceMock
            .Setup(s => s.ValidateTokenAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AuthUserDto>.Success(expectedUser));

        var useCase = new ValidateTokenUseCase(authServiceMock.Object);

        // Act
        var result = await useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(expectedUser.Username, result.Value!.Username);
        authServiceMock.Verify(s => s.ValidateTokenAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsFailure_WhenAuthServiceFails()
    {
        // Arrange
        var token = "invalid-token";
        var request = new TokenRequestDto { AccessToken = token };
        const string errorMessage = "Invalid token.";

        var authServiceMock = new Mock<IAuthService>();
        authServiceMock
            .Setup(s => s.ValidateTokenAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AuthUserDto>.Failure(errorMessage));

        var useCase = new ValidateTokenUseCase(authServiceMock.Object);

        // Act
        var result = await useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(errorMessage, result.Error);
        authServiceMock.Verify(s => s.ValidateTokenAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }
}

