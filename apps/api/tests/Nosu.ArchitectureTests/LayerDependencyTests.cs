using System.Reflection;
using NetArchTest.Rules;
using Nosu.BuildingBlocks.Application;
using Nosu.BuildingBlocks.Infrastructure.Outbox;
using Nosu.BuildingBlocks.Presentation.Endpoints;
using Nosu.SharedKernel;
using Shouldly;
using Xunit;

namespace Nosu.ArchitectureTests;

public sealed class LayerDependencyTests
{
    private static readonly Assembly _sharedKernelAssembly = typeof(Entity<>).Assembly;
    private static readonly Assembly _applicationBuildingBlocksAssembly = typeof(DependencyInjection).Assembly;
    private static readonly Assembly _infrastructureBuildingBlocksAssembly = typeof(OutboxMessage).Assembly;
    private static readonly Assembly _presentationBuildingBlocksAssembly = typeof(IEndpoint).Assembly;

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
        var moduleAssemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => a.GetName().Name?.StartsWith("Nosu.Modules.", StringComparison.Ordinal) == true)
            .ToArray();

        foreach (var assembly in moduleAssemblies)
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
                        "Nosu.Modules",
                        "Nosu.Api",
                        "Microsoft.EntityFrameworkCore",
                        "Microsoft.AspNetCore")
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
                        "Microsoft.EntityFrameworkCore")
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
        }
    }
}
