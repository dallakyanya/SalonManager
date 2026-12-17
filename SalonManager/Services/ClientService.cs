using Microsoft.EntityFrameworkCore;
using SalonManager.Data;
using SalonManager.Helpers;
using SalonManager.Models.Entities;

namespace SalonManager.Services;

public class ClientService : IClientService
{
    private readonly IDbContextFactory<SalonDbContext> _db;

    public ClientService(IDbContextFactory<SalonDbContext> db) => _db = db;

    public async Task<List<Client>> SearchAsync(string? text)
    {
        await using var db = await _db.CreateDbContextAsync();
        var clients = await db.Clients.AsNoTracking().OrderBy(c => c.FullName).ToListAsync();
        if (string.IsNullOrWhiteSpace(text))
            return clients;

        // телефон сравниваем по цифрам, имя без учёта регистра (SQLite для кириллицы так не умеет)
        var digits = new string(text.Where(char.IsDigit).ToArray());
        if (digits.Length == 11)
            digits = digits[1..];
        return clients.Where(c =>
            c.FullName.Contains(text.Trim(), StringComparison.CurrentCultureIgnoreCase) ||
            digits.Length >= 3 && c.Phone.Contains(digits)).ToList();
    }

    public async Task<Client?> FindByPhoneAsync(string phone)
    {
        var normalized = PhoneFormatter.Normalize(phone);
        await using var db = await _db.CreateDbContextAsync();
        return await db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Phone == normalized);
    }

    public async Task<List<Appointment>> GetHistoryAsync(int clientId)
    {
        await using var db = await _db.CreateDbContextAsync();
        return await db.Appointments.AsNoTracking()
            .Include(a => a.Service).Include(a => a.Employee).Include(a => a.Payment)
            .Where(a => a.ClientId == clientId)
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<Client> SaveAsync(Client client)
    {
        client.Phone = PhoneFormatter.Normalize(client.Phone) ?? throw new SalonException("Неверный номер телефона");

        await using var db = await _db.CreateDbContextAsync();
        var same = await db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Phone == client.Phone && c.Id != client.Id);
        if (same != null)
            throw new SalonException($"Этот телефон уже записан у клиента {same.FullName}");

        if (client.Id == 0)
            client.CreatedAt = DateTime.Now;
        db.Entry(client).State = client.Id == 0 ? EntityState.Added : EntityState.Modified;
        await db.SaveChangesAsync();
        return client;
    }

    public async Task DeleteAsync(int clientId)
    {
        await using var db = await _db.CreateDbContextAsync();
        if (await db.Appointments.AnyAsync(a => a.ClientId == clientId))
            throw new SalonException("У клиента есть записи, удалить его нельзя");
        await db.Clients.Where(c => c.Id == clientId).ExecuteDeleteAsync();
    }
}
