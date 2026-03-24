using Projects;

var builder = DistributedApplication.CreateBuilder(args);

var sql = builder.AddSqlServer("sql")
             .AddDatabase("sqlServer");

var front = builder.AddProject<front_end>("FrontEnd");

var ids = builder.AddProject<DuendeIDS>("Ids")
             .WithReference(sql)
             .WithReference(front) 
             .WaitFor(sql);

var bff = builder.AddProject<front_bff>("bff")
             .WithReference(ids)  
             .WaitFor(ids);


front.WithReference(bff);

builder.Build().Run();