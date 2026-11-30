using System.Reflection;
using NetArchTest.Rules;
using Nosu.BuildingBlocks.Application;
using Nosu.BuildingBlocks.Infrastructure.Outbox;
using Nosu.BuildingBlocks.Presentation.Endpoints;
using Nosu.Modules.Identity.Application;
using Nosu.Modules.Identity.Contracts;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Infrastructure;
using Nosu.Modules.Identity.Presentation;
using Nosu.SharedKernel;
using Shouldly;
using Xunit;

namespace Nosu.ArchitectureTests;

public sealed class LayerDependencyTests
{
    private static readonly Assembly _sharedKernelAssembly = typeof(Entity<>).Assembly;
    private static readonly Assembly _applicationBuildingBlocksAssembly =
        typeof(BuildingBlocks.Application.DependencyInjection).Assembly;
    private static readonly Assembly _infrastructureBuildingBlocksAssembly = typeof(OutboxMessage).Assembly;
    private static readonly Assembly _presentationBuildingBlocksAssembly = typeof(IEndpoint).Assembly;

    private static readonly Assembly[] _moduleAssemblies =
    [
        typeof(IPermissionCatalog).Assembly,
        typeof(IdentityDomainAssembly).Assembly,
        typeof(IdentityApplicationAssembly).Assembly,
        typeof(IdentityInfrastructureAssembly).Assembly,
        typeof(IdentityPresentationAssembly).Assembly,
    ];

    [Fact]
    public void SharedKernel_ShouldNotDependOn_HigherLayersOrFrameworks()
    {
        var result = Types.InAssembly(_sharedKernelAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Nosu.BuildingBlocks",
                "Nosu.Modules",
                "Nosu.Api",
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void ApplicationBuildingBlocks_ShouldNotDependOn_InfrastructurePresentationOrHost()
    {
        var result = Types.InAssembly(_applicationBuildingBlocksAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Nosu.BuildingBlocks.Infrastructure",
                "Nosu.BuildingBlocks.Presentation",
                "Nosu.Modules",
                "Nosu.Api",
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void InfrastructureBuildingBlocks_ShouldNotDependOn_PresentationOrHost()
    {
        var result = Types.InAssembly(_infrastructureBuildingBlocksAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Nosu.BuildingBlocks.Presentation",
                "Nosu.Modules",
                "Nosu.Api")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void PresentationBuildingBlocks_ShouldNotDependOn_InfrastructureOrEntityFramework()
    {
        var result = Types.InAssembly(_presentationBuildingBlocksAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Nosu.BuildingBlocks.Infrastructure",
                "Nosu.Modules",
                "Nosu.Api",
                "Microsoft.EntityFrameworkCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void Modules_ShouldRespectCleanArchitectureAndModuleBoundaries()
    {
        foreach (var assembly in _moduleAssemblies)
        {
            var assemblyName = assembly.GetName().Name!;
            var parts = assemblyName.Split('.');
            if (parts.Length < 4)
            {
                continue;
            }

            var moduleName = parts[2];
            var layer = parts[3];

            if (layer == "Domain")
            {
                Types.InAssembly(assembly)
                    .ShouldNot()
                    .HaveDependencyOnAny(
                        "Nosu.BuildingBlocks",
                        $"Nosu.Modules.{moduleName}.Application",
                        $"Nosu.Modules.{moduleName}.Infrastructure",
                        $"Nosu.Modules.{moduleName}.Presentation",
                        $"Nosu.Modules.{moduleName}.Contracts",
                        "Nosu.Api",
                        "Microsoft.EntityFrameworkCore",
                        "Microsoft.AspNetCore",
                        "Microsoft.Extensions.Identity")
                    .GetResult()
                    .IsSuccessful
                    .ShouldBeTrue($"{assemblyName} violated Domain dependency rules.");
            }
            else if (layer == "Application")
            {
                Types.InAssembly(assembly)
                    .ShouldNot()
                    .HaveDependencyOnAny(
                        $"Nosu.Modules.{moduleName}.Infrastructure",
                        $"Nosu.Modules.{moduleName}.Presentation",
                        "Nosu.BuildingBlocks.Infrastructure",
                        "Nosu.BuildingBlocks.Presentation",
                        "Nosu.Api",
                        "Microsoft.EntityFrameworkCore",
                        "Microsoft.AspNetCore",
                        "Microsoft.Extensions.Identity")
                    .GetResult()
                    .IsSuccessful
                    .ShouldBeTrue($"{assemblyName} violated Application dependency rules.");
            }
            else if (layer == "Presentation")
            {
                Types.InAssembly(assembly)
                    .ShouldNot()
                    .HaveDependencyOnAny(
                        $"Nosu.Modules.{moduleName}.Infrastructure",
                        "Nosu.BuildingBlocks.Infrastructure",
                        "Nosu.Api",
                        "Microsoft.EntityFrameworkCore")
                    .GetResult()
                    .IsSuccessful
                    .ShouldBeTrue($"{assemblyName} violated Presentation dependency rules.");
            }
            else if (layer == "Contracts")
            {
                Types.InAssembly(assembly)
                    .ShouldNot()
                    .HaveDependencyOnAny(
                        "Nosu.BuildingBlocks",
                        "Nosu.Api",
                        $"Nosu.Modules.{moduleName}.Domain",
                        $"Nosu.Modules.{moduleName}.Application",
                        $"Nosu.Modules.{moduleName}.Infrastructure",
                        $"Nosu.Modules.{moduleName}.Presentation",
                        "Microsoft.EntityFrameworkCore",
                        "Microsoft.AspNetCore")
                    .GetResult()
                    .IsSuccessful
                    .ShouldBeTrue($"{assemblyName} violated Contracts dependency rules.");
            }
        }
    }
}
