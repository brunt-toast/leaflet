using Api.Database;
using Api.Entities;
using Core.Dto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Storage;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
internal sealed class MessagesController : ControllerBase
{
    private readonly ApiContext _dbContext;

    public MessagesController(ApiContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public ActionResult<IEnumerable<MessageDto>> Get(string b64Channel, int skip = 0, int take = 50)
    {
        byte[] channel = Convert.FromBase64String(b64Channel);
        IEnumerable<MessageDto> ret = _dbContext.Messages
            .OrderByDescending(x => x.Id)
            .Where(x => x.Channel == channel)
            .Skip(skip)
            .Take(take)
            .Select(x => new MessageDto
            {
                Id = x.Id,
                Data = x.Data,
                Channel = x.Channel
            });

        return Ok(ret);
    }

    [HttpPost]
    public async Task<ActionResult> Post(MessageDto dto)
    {
        await using IDbContextTransaction trans = await _dbContext.Database.BeginTransactionAsync();

        await _dbContext.Messages.AddAsync(new MessageEntity
        {
            Id = dto.Id,
            Data = dto.Data,
            Channel = dto.Channel
        });

        await _dbContext.SaveChangesAsync();
        await trans.CommitAsync();
        return Created();
    }
}
