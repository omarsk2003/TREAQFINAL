using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Traeq.Models;

namespace Traeq.Data;

public static class DemoDataSeeder
{
    private const string Password = "Demo@1234";

    public static async Task InitializeAsync(AppDbContext db, UserManager<User> users)
    {
        var customer = await GetOrCreateUserAsync(users, "customer@traeq.test", "demo.customer", "Demo Customer", "User");
        var owner = await GetOrCreateUserAsync(users, "pharmacy@traeq.test", "demo.pharmacy", "Demo Pharmacy Owner", "Pharmacy");
        var secondOwner = await GetOrCreateUserAsync(users, "pharmacy2@traeq.test", "demo.pharmacy2", "Second Pharmacy Owner", "Pharmacy");
        var employee = await GetOrCreateUserAsync(users, "employee@traeq.test", "demo.employee", "Demo Employee", "Employee");
        if (!await users.IsInRoleAsync(employee, "Pharmacy"))
            await users.AddToRoleAsync(employee, "Pharmacy");

        var first = await GetOrCreatePharmacyAsync(db, owner, "Amman Central Pharmacy", "DEMO-PH-001", 31.9539, 35.9106);
        var second = await GetOrCreatePharmacyAsync(db, secondOwner, "West Amman Pharmacy", "DEMO-PH-002", 31.9676, 35.8780);

        if (employee.PharmacyId != first.Id)
        {
            employee.PharmacyId = first.Id;
            employee.CanAddMedicine = true;
            employee.CanEditMedicine = true;
            employee.CanDeleteMedicine = true;
            employee.CanViewDashboard = true;
            await users.UpdateAsync(employee);
        }

        var paracetamol = await GetOrCreateMedicineAsync(db, first.Id, "Demo Paracetamol 500mg", "Painkillers", 2.50m, 80);
        var vitamin = await GetOrCreateMedicineAsync(db, first.Id, "Demo Vitamin C", "Vitamins", 6.00m, 45);
        await GetOrCreateMedicineAsync(db, first.Id, "Demo Ibuprofen 200mg", "Anti-inflammatory", 3.75m, 35);
        await GetOrCreateMedicineAsync(db, second.Id, "Demo Zinc Supplement", "Supplements", 5.25m, 60);
        await GetOrCreateMedicineAsync(db, second.Id, "Demo Blood Pressure Monitor", "Chronic Diseases", 24.00m, 12);

        if (!await db.UserAddresses.AnyAsync(a => a.UserId == customer.Id))
        {
            db.UserAddresses.Add(new UserAddress { UserId = customer.Id, City = "Amman", District = "Abdali", FullAddress = "Demo address, Building 10", PhoneNumber = "0790000000", Latitude = 31.9632, Longitude = 35.9090 });
        }

        if (!await db.PharmacyPromoCodes.AnyAsync(p => p.PharmacyId == first.Id && p.Code == "DEMO10"))
        {
            db.PharmacyPromoCodes.Add(new PharmacyPromoCode { PharmacyId = first.Id, Code = "DEMO10", DiscountPercent = 10, StartDateTime = DateTime.Now.AddYears(-1), EndDateTime = DateTime.Now.AddYears(5), CreatedAt = DateTime.Now, IsActive = true });
        }

        if (!await db.Carts.AnyAsync(c => c.UserId == customer.Id && c.MedicineId == vitamin.Id && !c.IsCheckedOut))
        {
            db.Carts.Add(new Cart { UserId = customer.Id, MedicineId = vitamin.Id, PharmacyId = first.Id, Quantity = 2, UnitPrice = 6.00m, TotalPrice = 12.00m, IsActive = true, CreateDate = DateTime.Now });
        }

        await db.SaveChangesAsync();

        if (!await db.Orders.AnyAsync(o => o.UserId == customer.Id && o.ShippingAddressDetails != null && o.ShippingAddressDetails.StartsWith("Demo cycle:")))
        {
            var statuses = new[] { "Pending", "Accepted", "Ready", "OutForDelivery", "Completed", "Rejected", "Canceled" };
            foreach (var status in statuses)
            {
                var order = new Order
                {
                    UserId = customer.Id, PharmacyId = first.Id,
                    OrderDate = DateTime.Now.AddDays(status == "Pending" ? 0 : -3),
                    CancelAllowedUntil = DateTime.Now.AddHours(status == "Pending" ? 2 : -1),
                    Subtotal = 5.00m, DiscountAmount = 0, TotalAmount = 5.00m,
                    OrderStatus = status, PaymentMethod = "CashOnDelivery", IsPaid = status == "Completed",
                    DeliveryMethod = status == "Ready" ? "Pickup" : "Delivery",
                    ShippingCity = "Amman", ShippingDistrict = "Abdali",
                    ShippingAddressDetails = $"Demo cycle: {status}", ShippingPhoneNumber = "0790000000",
                    RejectionReason = status == "Rejected" ? "Demo: item unavailable" : null,
                    IsCanceled = status == "Canceled",
                    OrderItems = new List<OrderItem> { new() { MedicineId = paracetamol.Id, Quantity = 2, UnitPrice = 2.50m } }
                };
                db.Orders.Add(order);
            }
            await db.SaveChangesAsync();
        }
    }

    private static async Task<User> GetOrCreateUserAsync(UserManager<User> users, string email, string username, string name, string role)
    {
        var user = await users.FindByEmailAsync(email);
        if (user != null) return user;
        user = new User { UserName = username, Email = email, FullName = name, AccountType = role, City = "Amman", District = "Abdali", IsActive = true, EmailConfirmed = true, CreateDate = DateTime.Now };
        var result = await users.CreateAsync(user, Password);
        if (!result.Succeeded) throw new InvalidOperationException($"Demo user {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        if (role != "Employee") await users.AddToRoleAsync(user, role);
        return user;
    }

    private static async Task<PharmacyLegalInfo> GetOrCreatePharmacyAsync(AppDbContext db, User owner, string name, string license, double latitude, double longitude)
    {
        var pharmacy = await db.PharmacyLegalInfos.FirstOrDefaultAsync(p => p.LicenseNumber == license);
        if (pharmacy != null) return pharmacy;
        pharmacy = new PharmacyLegalInfo { UserId = owner.Id, PharmacyName = name, LicenseNumber = license, OwnerName = owner.FullName, Latitude = latitude, Longitude = longitude, IsActive = true, CreateDate = DateTime.Now };
        db.PharmacyLegalInfos.Add(pharmacy);
        await db.SaveChangesAsync();
        return pharmacy;
    }

    private static async Task<Medicine> GetOrCreateMedicineAsync(AppDbContext db, int pharmacyId, string name, string category, decimal price, int quantity)
    {
        var medicine = await db.Medicines.FirstOrDefaultAsync(m => m.PharmacyLegalInfoId == pharmacyId && m.MedicineName == name);
        if (medicine != null) return medicine;
        medicine = new Medicine { PharmacyLegalInfoId = pharmacyId, MedicineName = name, ScientificName = name, MedicineDescription = "Demo product for testing the shopping and order flow.", Category = category, Price = price, Quantity = quantity, ExpiryDate = DateTime.Now.AddYears(2), IsActive = true, CreateDate = DateTime.Now };
        db.Medicines.Add(medicine);
        await db.SaveChangesAsync();
        return medicine;
    }
}
