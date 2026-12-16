using System;
using System.Data.Common;
using Forester.DAL.Data;
using Forester.Domain.Entities;

namespace Forester.IntegrationTests;

public static class Utilities
{
    public static void InitializeDbForTests(ForesterDBContext db)
    {
        db.Logs.RemoveRange(db.Logs);
        db.Users.RemoveRange(db.Users);



        db.SaveChanges();
    }
}
