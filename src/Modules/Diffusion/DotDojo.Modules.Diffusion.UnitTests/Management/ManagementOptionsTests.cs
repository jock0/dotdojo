using DotDojo.Modules.Diffusion.Infrastructure;
using DotDojo.Modules.Diffusion.Infrastructure.Management;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace DotDojo.Modules.Diffusion.UnitTests.Management;

public class ManagementOptionsTests
{
    [Fact]
    public void TheModuleFile_Should_KeepTheManagementPortOff()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(RepositoryRoot(), "src", "API", "DotDojo.Api", "modules.diffusion.json"))
            .Build();

        configuration.GetSection(ManagementOptions.Section).Get<ManagementOptions>()?.Port.Should().BeNull();
    }

    [Fact]
    public void ThePort_Should_BeAdded_ToTheHttpPortsOfTheContainer()
    {
        ManagementOptions.ListenerSetting(urls: null, httpPorts: "8080", 8081)
            .Should().Be(("http_ports", "8080;8081"));
    }

    [Fact]
    public void ThePort_Should_BeAdded_ToTheUrlsOfDevelopment()
    {
        ManagementOptions.ListenerSetting("https://localhost:7001;http://localhost:5001", "8080", 8081)
            .Should().Be(("urls", "https://localhost:7001;http://localhost:5001;http://*:8081"));
    }

    [Fact]
    public void WithNothingSet_Should_KeepTheDefaultAddress_AndAddThePort()
    {
        ManagementOptions.ListenerSetting(null, null, 8081)
            .Should().Be(("urls", "http://localhost:5000;http://*:8081"));
    }

    [Fact]
    public void WithoutPort_Should_ChangeNoSetting()
    {
        ConfigureWebHostBuilder webHost = WebHost();

        webHost.UseDiffusionManagementPort(new ConfigurationBuilder().Build());

        webHost.GetSetting("http_ports").Should().Be("8080");
        webHost.GetSetting("urls").Should().BeNullOrEmpty();
    }

    [Fact]
    public void WithAPort_Should_ListenOnItToo()
    {
        ConfigureWebHostBuilder webHost = WebHost();
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Diffusion:Management:Port"] = "8081" })
            .Build();

        webHost.UseDiffusionManagementPort(configuration);

        webHost.GetSetting("http_ports").Should().Be("8080;8081");
    }

    // The web host of a container: ASPNETCORE_HTTP_PORTS=8080, no ASPNETCORE_URLS.
    private static ConfigureWebHostBuilder WebHost()
    {
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseSetting("urls", null);
        builder.WebHost.UseSetting("http_ports", "8080");
        return builder.WebHost;
    }

    private static string RepositoryRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);

        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "DotDojo.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("DotDojo.slnx not found above the test folder");
    }
}
