using Api.Controllers;
using Api.Database;
using Api.Entities;
using ApiTests.DataSources.Controllers.MessagesControllerTests;
using CommunityToolkit.Mvvm.Messaging;
using Core.Dto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ApiTests.Tests.Controllers;

[TestClass]
public sealed class MessagesControllerTests
{
    private static readonly byte[] s_channel = [1, 2, 3];
    private static readonly byte[] s_otherChannel = [4, 5, 6];

    private SqliteConnection _connection = null!;
    private ApiContext _dbContext = null!;
    private MessagesController _controller = null!;

    [TestInitialize]
    public void Initialize()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _dbContext = CreateContext();
        _dbContext.Database.EnsureCreated();
        _controller = new MessagesController(_dbContext, new WeakReferenceMessenger());
    }

    [TestCleanup]
    public void Cleanup()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }

    [TestMethod]
    public void Get_ShouldReturnEmpty_WhenChannelHasNoMessages()
    {
        List<MessageDto> result = GetMessages(s_channel);

        Assert.IsEmpty(result);
    }

    [TestMethod]
    public void Get_ShouldReturnOnlyMessagesInChannel()
    {
        Seed(CreateMessage(1, s_channel), CreateMessage(2, s_otherChannel));

        List<MessageDto> result = GetMessages(s_channel);

        Assert.HasCount(1, result);
        Assert.AreEqual(CreateId(1), result[0].Id);
    }

    [TestMethod]
    public void Get_ShouldOrderByIdDescending()
    {
        Seed(CreateMessage(2, s_channel), CreateMessage(1, s_channel), CreateMessage(3, s_channel));

        List<MessageDto> result = GetMessages(s_channel);

        CollectionAssert.AreEqual(new[] { CreateId(3), CreateId(2), CreateId(1) }, result.Select(x => x.Id).ToArray());
    }

    [TestMethod]
    [GetSkipAndTakeDataSource]
    public void Get_ShouldApplySkipAndTake(int skip, int take, int[] expectedIds)
    {
        Seed(Enumerable.Range(1, 5).Select(x => CreateMessage(x, s_channel)).ToArray());

        List<MessageDto> result = GetMessages(s_channel, skip, take);

        CollectionAssert.AreEqual(expectedIds.Select(CreateId).ToArray(), result.Select(x => x.Id).ToArray());
    }

    [TestMethod]
    public void Get_ShouldMapAllFields()
    {
        MessageEntity message = new()
        {
            Id = CreateId(1),
            Data = [10, 11],
            Channel = s_channel
        };
        Seed(message);

        MessageDto result = GetMessages(s_channel).Single();

        Assert.AreEqual(message.Id, result.Id);
        CollectionAssert.AreEqual(message.Data, result.Data);
        CollectionAssert.AreEqual(message.Channel, result.Channel);
    }

    [TestMethod]
    public async Task Post_ShouldReturnCreated()
    {
        ActionResult result = await _controller.Post(CreateDto(1));

        Assert.IsInstanceOfType<CreatedResult>(result);
    }

    [TestMethod]
    public async Task Post_ShouldPersistMessage()
    {
        MessageDto dto = CreateDto(1);

        await _controller.Post(dto);

        await using ApiContext verifyContext = CreateContext();
        MessageEntity? saved = await verifyContext.Messages.SingleOrDefaultAsync(x => x.Id == dto.Id);
        Assert.IsNotNull(saved);
        CollectionAssert.AreEqual(dto.Data, saved.Data);
        CollectionAssert.AreEqual(dto.Channel, saved.Channel);
    }

    private ApiContext CreateContext()
    {
        DbContextOptions<ApiContext> options = new DbContextOptionsBuilder<ApiContext>()
            .UseSqlite(_connection)
            .Options;
        return new ApiContext(options);
    }

    private void Seed(params MessageEntity[] messages)
    {
        using ApiContext seedContext = CreateContext();
        seedContext.Messages.AddRange(messages);
        seedContext.SaveChanges();
    }

    private List<MessageDto> GetMessages(byte[] channel, int skip = 0, int take = 50)
    {
        ActionResult<IEnumerable<MessageDto>> result = _controller.Get(Convert.ToBase64String(channel), skip, take);
        OkObjectResult ok = Assert.IsInstanceOfType<OkObjectResult>(result.Result);
        IEnumerable<MessageDto> messages = Assert.IsInstanceOfType<IEnumerable<MessageDto>>(ok.Value);
        return messages.ToList();
    }

    private static Guid CreateId(int value)
    {
        return new Guid($"00000000-0000-0000-0000-{value:D12}");
    }

    private static MessageEntity CreateMessage(int id, byte[] channel)
    {
        return new MessageEntity
        {
            Id = CreateId(id),
            Channel = channel
        };
    }

    private static MessageDto CreateDto(int id)
    {
        return new MessageDto
        {
            Id = CreateId(id),
            Data = [1, 2],
            Channel = s_channel
        };
    }
}
