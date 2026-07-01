var builder = DistributedApplication.CreateBuilder(args);

builder.AddSqlServer("bdtestserver").AddDatabase("bdtest");

builder.Build().Run();
