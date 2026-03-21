using Microsoft.EntityFrameworkCore;
using PMS.Domain.Entities;
using PMS.Domain.Enums;

namespace PMS.Infrastructure.Persistence;

public static class SeedData
{
    /// <summary>
    /// Wipe all data and reseed. Call with force=true to clear existing data.
    /// </summary>
    public static async Task SeedAsync(PmsDbContext context, bool force = false)
    {
        if (!force && context.Employees.IgnoreQueryFilters().Any()) return;

        if (force)
        {
            // Truncate in FK-safe order
            await context.Database.ExecuteSqlRawAsync("""
                TRUNCATE TABLE "Notifications" CASCADE;
                TRUNCATE TABLE "MessageLogs" CASCADE;
                TRUNCATE TABLE "ConversationSessions" CASCADE;
                TRUNCATE TABLE "KeyResults" CASCADE;
                TRUNCATE TABLE "Goals" CASCADE;
                TRUNCATE TABLE "AuditLogs" CASCADE;
                TRUNCATE TABLE "SageSyncs" CASCADE;
                UPDATE "Departments" SET "HeadId" = NULL;
                DELETE FROM "Employees";
                DELETE FROM "Departments";
                """);
        }
        else if (context.Employees.IgnoreQueryFilters().Any())
        {
            return;
        }

        var now = DateTime.UtcNow;

        // ── South African first & last names ──────────────────────────────
        string[] firstNamesMale =
        [
            "Thabo", "Sipho", "Bongani", "Mandla", "Sifiso", "Nhlanhla", "Themba", "Lungelo",
            "Vusi", "Mpho", "Kagiso", "Tshepo", "Lebo", "Jabu", "Sibusiso", "Mzwandile",
            "Andile", "Blessing", "Dumisani", "Elias", "Fanuel", "Gift", "Hendrick", "Isaac",
            "Johannes", "Kenneth", "Luthando", "Moses", "Neo", "Oscar", "Petrus", "Quinton",
            "Reuben", "Solly", "Thabiso", "Unathi", "Victor", "Willem", "Xolani", "Yusuf",
            "Zandile", "Abel", "Bheki", "Cyril", "David", "Ernest", "Frans", "George",
            "Hamilton", "Innocent", "Jacob", "Kabelo", "Lucky", "Mthunzi", "Njabulo", "Obed",
            "Patrick", "Richard", "Samuel", "Thulani", "Ulrich"
        ];

        string[] firstNamesFemale =
        [
            "Nomsa", "Lerato", "Zanele", "Naledi", "Ntombi", "Palesa", "Refilwe", "Sindi",
            "Thandi", "Lindiwe", "Ayanda", "Bongiwe", "Cynthia", "Dineo", "Esther", "Flora",
            "Grace", "Hlengiwe", "Irene", "Janet", "Kelebogile", "Lulama", "Maria", "Nokuthula",
            "Olivia", "Precious", "Queen", "Ruth", "Sizakele", "Thandeka", "Ursula", "Violet",
            "Winnie", "Xoliswa", "Yvonne", "Zodwa", "Agnes", "Busisiwe", "Catherine", "Dorothy",
            "Elizabeth", "Florence", "Gladys", "Helen", "Isabella", "Joyce", "Keitumetse",
            "Lebogang", "Mapule", "Nandi", "Ophelia"
        ];

        string[] lastNames =
        [
            "Mokoena", "Molefe", "Dlamini", "Ndlovu", "Khumalo", "Zulu", "Nkosi", "Mthembu",
            "Ngcobo", "Shabalala", "Mkhize", "Baloyi", "Mahlangu", "Sithole", "Maseko",
            "Mabaso", "Van der Merwe", "Botha", "Pretorius", "Joubert", "Steyn", "Venter",
            "Swanepoel", "Coetzee", "Barnard", "Naidoo", "Pillay", "Govender", "Maharaj",
            "Singh", "Patel", "Naicker", "Reddy", "Chetty", "Moosa", "Abrahams", "Williams",
            "Jacobs", "Adams", "Moses", "Petersen", "Hendriks", "Isaacs", "Meyer", "Jansen",
            "De Villiers", "Erasmus", "Marais", "Le Roux", "Lombard", "Kruger", "Fourie",
            "Bezuidenhout", "Motaung", "Radebe", "Zwane", "Mofokeng", "Tshabalala", "Mthethwa",
            "Kubheka", "Buthelezi", "Xaba", "Hlongwane", "Cele", "Mbatha", "Gumede", "Vilakazi"
        ];

        var rand = new Random(42); // fixed seed for reproducibility

        string PickMale() => firstNamesMale[rand.Next(firstNamesMale.Length)];
        string PickFemale() => firstNamesFemale[rand.Next(firstNamesFemale.Length)];
        string PickLast() => lastNames[rand.Next(lastNames.Length)];
        string Phone() => $"+27{rand.Next(60, 85):D2}{rand.Next(100, 999)}{rand.Next(1000, 9999)}";

        var usedEmails = new HashSet<string>();
        string UniqueEmail(string first, string last)
        {
            var baseName = $"{first.ToLower().Replace(" ", "")}.{last.ToLower().Replace(" ", "")}";
            var email = $"{baseName}@company.co.za";
            var i = 2;
            while (!usedEmails.Add(email))
            {
                email = $"{baseName}{i}@company.co.za";
                i++;
            }
            return email;
        }

        // ── Department hierarchy ──────────────────────────────────────────
        // Level 0: Root company
        // Level 1: Divisions (8)
        // Level 2: Departments (variable per division)
        // Level 3-4: Sub-departments / teams (only some branches)

        var allDepartments = new List<Department>();

        Department MakeDept(string name, Department? parent = null)
        {
            var d = new Department
            {
                Name = name,
                ParentDepartmentId = parent?.Id,
                SageDepartmentId = $"SAGE-D{allDepartments.Count + 1:D3}",
                CreatedAt = now,
                UpdatedAt = now,
            };
            allDepartments.Add(d);
            return d;
        }

        // ── Build the tree ────────────────────────────────────────────────
        // Level 1 divisions
        var operations      = MakeDept("Operations");
        var engineering      = MakeDept("Engineering & Technical");
        var finance          = MakeDept("Finance");
        var hr               = MakeDept("Human Resources");
        var safetyCompliance = MakeDept("Safety & Compliance");
        var logistics        = MakeDept("Logistics & Supply Chain");
        var it               = MakeDept("Information Technology");
        var commercial       = MakeDept("Commercial & Sales");

        // Level 2 under Operations (large — this is an industrial company)
        var opsPlantA    = MakeDept("Plant A Operations", operations);
        var opsPlantB    = MakeDept("Plant B Operations", operations);
        var opsMaint     = MakeDept("Maintenance", operations);
        var opsQuality   = MakeDept("Quality Control", operations);
        var opsPlanning  = MakeDept("Production Planning", operations);

        // Level 3 under Plant A (deep branch)
        var plantAShift1 = MakeDept("Plant A — Shift 1", opsPlantA);
        var plantAShift2 = MakeDept("Plant A — Shift 2", opsPlantA);
        var plantAShift3 = MakeDept("Plant A — Shift 3", opsPlantA);

        // Level 4 under Shift 1 (deepest branch)
        var shift1Packing  = MakeDept("Shift 1 — Packing Line", plantAShift1);
        var shift1Assembly = MakeDept("Shift 1 — Assembly", plantAShift1);

        // Level 3 under Plant B
        var plantBDay   = MakeDept("Plant B — Day Shift", opsPlantB);
        var plantBNight = MakeDept("Plant B — Night Shift", opsPlantB);

        // Level 3 under Maintenance
        var maintElec  = MakeDept("Electrical Maintenance", opsMaint);
        var maintMech  = MakeDept("Mechanical Maintenance", opsMaint);

        // Level 2 under Engineering
        var engDesign   = MakeDept("Design Engineering", engineering);
        var engProcess  = MakeDept("Process Engineering", engineering);
        var engProjects = MakeDept("Projects & Capital Works", engineering);

        // Level 2 under Finance
        var finAccounts = MakeDept("Accounts & Reporting", finance);
        var finPayroll  = MakeDept("Payroll", finance);
        var finProcure  = MakeDept("Procurement", finance);

        // Level 2 under HR
        var hrRecruitment = MakeDept("Recruitment & Talent", hr);
        var hrTraining    = MakeDept("Training & Development", hr);
        var hrAdmin       = MakeDept("HR Administration", hr);

        // Level 2 under Safety
        var safetyField  = MakeDept("Field Safety Officers", safetyCompliance);
        var safetyEnv    = MakeDept("Environmental Compliance", safetyCompliance);

        // Level 2 under Logistics
        var logWarehouse = MakeDept("Warehouse", logistics);
        var logTransport = MakeDept("Transport & Fleet", logistics);
        var logImport    = MakeDept("Import / Export", logistics);

        // Level 2 under IT (shallow — small department)
        var itInfra = MakeDept("Infrastructure & Support", it);
        var itDev   = MakeDept("Software Development", it);

        // Level 2 under Commercial
        var commSales    = MakeDept("Sales", commercial);
        var commMarketing = MakeDept("Marketing", commercial);
        var commCustServ = MakeDept("Customer Service", commercial);

        // Total: 8 L1 + 19 L2 + 9 L3 + 2 L4 = 38 departments

        // Save departments (without heads)
        context.Departments.AddRange(allDepartments);
        await context.SaveChangesAsync();

        // ── Employees ─────────────────────────────────────────────────────
        var allEmployees = new List<Employee>();
        var departmentHeads = new Dictionary<Guid, Employee>();

        Employee MakeEmployee(string firstName, string lastName, string title,
            string jobLevel, Department dept, Employee? manager,
            Role role, PreferredChannel channel = PreferredChannel.WhatsApp)
        {
            var emp = new Employee
            {
                FirstName = firstName,
                LastName = lastName,
                Email = UniqueEmail(firstName, lastName),
                Title = title,
                JobLevel = jobLevel,
                PhoneNumber = Phone(),
                HireDate = now.AddDays(-rand.Next(180, 3650)),
                SageEmployeeId = $"SAGE-E{allEmployees.Count + 1:D4}",
                DepartmentId = dept.Id,
                ManagerId = manager?.Id,
                Role = role,
                Status = EmployeeStatus.Active,
                PreferredChannel = channel,
                CreatedAt = now,
                UpdatedAt = now,
            };
            allEmployees.Add(emp);
            return emp;
        }

        // ── CEO ───────────────────────────────────────────────────────────
        var ceo = MakeEmployee("Andile", "Nkosi", "Chief Executive Officer", "12",
            operations, null,
            Role.Employee | Role.Executive,
            PreferredChannel.Web);

        // ── VPs (L1 heads) ────────────────────────────────────────────────
        var vpOps = MakeEmployee("Thabo", "Molefe", "VP Operations", "11",
            operations, ceo, Role.Employee | Role.Manager | Role.DepartmentHead | Role.Executive,
            PreferredChannel.Web);
        departmentHeads[operations.Id] = vpOps;

        var vpEng = MakeEmployee("Pieter", "Van der Merwe", "VP Engineering", "11",
            engineering, ceo, Role.Employee | Role.Manager | Role.DepartmentHead | Role.Executive,
            PreferredChannel.Web);
        departmentHeads[engineering.Id] = vpEng;

        var cfo = MakeEmployee("Naledi", "Joubert", "Chief Financial Officer", "11",
            finance, ceo, Role.Employee | Role.Manager | Role.DepartmentHead | Role.Executive,
            PreferredChannel.Web);
        departmentHeads[finance.Id] = cfo;

        var vpHr = MakeEmployee("Sarah", "Mokoena", "VP Human Resources", "11",
            hr, ceo, Role.Employee | Role.Manager | Role.DepartmentHead | Role.Executive | Role.HRAdmin,
            PreferredChannel.Web);
        departmentHeads[hr.Id] = vpHr;

        var vpSafety = MakeEmployee("Dumisani", "Sithole", "VP Safety & Compliance", "11",
            safetyCompliance, ceo, Role.Employee | Role.Manager | Role.DepartmentHead | Role.Executive,
            PreferredChannel.Web);
        departmentHeads[safetyCompliance.Id] = vpSafety;

        var vpLogistics = MakeEmployee("Frikkie", "Steyn", "VP Logistics", "11",
            logistics, ceo, Role.Employee | Role.Manager | Role.DepartmentHead | Role.Executive,
            PreferredChannel.Web);
        departmentHeads[logistics.Id] = vpLogistics;

        var cio = MakeEmployee("Raj", "Naidoo", "Chief Information Officer", "11",
            it, ceo, Role.Employee | Role.Manager | Role.DepartmentHead | Role.Executive,
            PreferredChannel.Web);
        departmentHeads[it.Id] = cio;

        var vpCommercial = MakeEmployee("Zanele", "Mkhize", "VP Commercial", "11",
            commercial, ceo, Role.Employee | Role.Manager | Role.DepartmentHead | Role.Executive,
            PreferredChannel.Web);
        departmentHeads[commercial.Id] = vpCommercial;

        // ── Directors / L2 heads ──────────────────────────────────────────
        Employee MakeDirector(string first, string last, string title, Department dept, Employee vp)
        {
            var e = MakeEmployee(first, last, title, "9", dept, vp,
                Role.Employee | Role.Manager | Role.DepartmentHead,
                PreferredChannel.Web);
            departmentHeads[dept.Id] = e;
            return e;
        }

        // Operations directors
        var dirPlantA   = MakeDirector("Bongani", "Zulu", "Plant A Director", opsPlantA, vpOps);
        var dirPlantB   = MakeDirector("Mandla", "Shabalala", "Plant B Director", opsPlantB, vpOps);
        var dirMaint    = MakeDirector("Hendrik", "Botha", "Maintenance Director", opsMaint, vpOps);
        var dirQuality  = MakeDirector("Lindiwe", "Ngcobo", "Quality Director", opsQuality, vpOps);
        var dirPlanning = MakeDirector("Tshepo", "Radebe", "Planning Manager", opsPlanning, vpOps);

        // Engineering directors
        var dirDesign   = MakeDirector("Johan", "Pretorius", "Design Engineering Manager", engDesign, vpEng);
        var dirProcess  = MakeDirector("Sipho", "Dlamini", "Process Engineering Manager", engProcess, vpEng);
        var dirProjects = MakeDirector("Francois", "Coetzee", "Projects Director", engProjects, vpEng);

        // Finance directors
        var dirAccounts = MakeDirector("Ayanda", "Mabaso", "Financial Manager", finAccounts, cfo);
        var dirPayroll  = MakeDirector("Irene", "Govender", "Payroll Manager", finPayroll, cfo);
        var dirProcure  = MakeDirector("Kenneth", "Kruger", "Procurement Manager", finProcure, cfo);

        // HR directors
        var dirRecruit  = MakeDirector("Palesa", "Motaung", "Talent Acquisition Manager", hrRecruitment, vpHr);
        var dirTraining = MakeDirector("Grace", "Mbatha", "Training Manager", hrTraining, vpHr);
        var dirHrAdmin  = MakeDirector("Refilwe", "Mofokeng", "HR Admin Manager", hrAdmin, vpHr);

        // Safety
        var dirFieldSafety = MakeDirector("Moses", "Buthelezi", "Field Safety Manager", safetyField, vpSafety);
        var dirEnvComp     = MakeDirector("Catherine", "Erasmus", "Environmental Manager", safetyEnv, vpSafety);

        // Logistics
        var dirWarehouse = MakeDirector("Lucky", "Hlongwane", "Warehouse Manager", logWarehouse, vpLogistics);
        var dirTransport = MakeDirector("Petrus", "Marais", "Transport Manager", logTransport, vpLogistics);
        var dirImport    = MakeDirector("Suren", "Pillay", "Import/Export Manager", logImport, vpLogistics);

        // IT
        var dirInfra = MakeDirector("Werner", "Barnard", "IT Infrastructure Manager", itInfra, cio);
        var dirDev   = MakeDirector("Kagiso", "Maseko", "Development Manager", itDev, cio);

        // Commercial
        var dirSales   = MakeDirector("Nomsa", "Gumede", "Sales Director", commSales, vpCommercial);
        var dirMkt     = MakeDirector("Helen", "Le Roux", "Marketing Manager", commMarketing, vpCommercial);
        var dirCustSvc = MakeDirector("Precious", "Vilakazi", "Customer Service Manager", commCustServ, vpCommercial);

        // ── L3 heads (shift supervisors, sub-team leads) ──────────────────
        Employee MakeSupervisor(string first, string last, string title, Department dept, Employee dir, PreferredChannel ch = PreferredChannel.WhatsApp)
        {
            var e = MakeEmployee(first, last, title, "7", dept, dir,
                Role.Employee | Role.Manager | Role.DepartmentHead, ch);
            departmentHeads[dept.Id] = e;
            return e;
        }

        var supShift1   = MakeSupervisor("Vusi", "Cele", "Shift 1 Supervisor", plantAShift1, dirPlantA);
        var supShift2   = MakeSupervisor("Fanuel", "Xaba", "Shift 2 Supervisor", plantAShift2, dirPlantA);
        var supShift3   = MakeSupervisor("Isaac", "Mthethwa", "Shift 3 Supervisor", plantAShift3, dirPlantA);
        var supPlantBDay   = MakeSupervisor("Elias", "Zwane", "Day Shift Supervisor", plantBDay, dirPlantB);
        var supPlantBNight = MakeSupervisor("Jabu", "Kubheka", "Night Shift Supervisor", plantBNight, dirPlantB);
        var supElec     = MakeSupervisor("Solly", "Tshabalala", "Electrical Supervisor", maintElec, dirMaint);
        var supMech     = MakeSupervisor("Reuben", "Hendriks", "Mechanical Supervisor", maintMech, dirMaint);

        // L4 heads
        Employee MakeTeamLead(string first, string last, string title, Department dept, Employee sup)
        {
            var e = MakeEmployee(first, last, title, "6", dept, sup,
                Role.Employee | Role.Manager | Role.DepartmentHead, PreferredChannel.WhatsApp);
            departmentHeads[dept.Id] = e;
            return e;
        }

        var leadPacking  = MakeTeamLead("Themba", "Mahlangu", "Packing Line Lead", shift1Packing, supShift1);
        var leadAssembly = MakeTeamLead("Sifiso", "Baloyi", "Assembly Lead", shift1Assembly, supShift1);

        // ── HR Admins (a few extras beyond Sarah) ─────────────────────────
        MakeEmployee(PickFemale(), PickLast(), "HR Officer", "5", hrAdmin, dirHrAdmin,
            Role.Employee | Role.HRAdmin, PreferredChannel.Web);
        MakeEmployee(PickFemale(), PickLast(), "HR Coordinator", "4", hrRecruitment, dirRecruit,
            Role.Employee | Role.HRAdmin, PreferredChannel.Web);

        // ── Bulk workers ──────────────────────────────────────────────────
        // Distribution: heavily weighted to Operations / blue collar
        // Tuple: (department, manager, count, titlePattern, jobLevel, blueCollar)
        var bulkConfig = new (Department dept, Employee mgr, int count, string title, string level, bool blueCollar)[]
        {
            // Plant A shifts — big teams
            (shift1Packing,  leadPacking,   32, "Packing Operator",      "2", true),
            (shift1Assembly, leadAssembly,  28, "Assembly Operator",     "2", true),
            (plantAShift2,   supShift2,     42, "Production Operator",   "2", true),
            (plantAShift3,   supShift3,     40, "Production Operator",   "2", true),

            // Plant B
            (plantBDay,      supPlantBDay,  45, "Plant Operator",        "2", true),
            (plantBNight,    supPlantBNight,40, "Plant Operator",        "2", true),

            // Maintenance
            (maintElec,      supElec,       15, "Electrician",           "3", true),
            (maintMech,      supMech,       18, "Fitter & Turner",       "3", true),

            // Quality
            (opsQuality,     dirQuality,    10, "Quality Inspector",     "4", true),

            // Planning (on the factory floor)
            (opsPlanning,    dirPlanning,    6, "Production Planner",    "5", true),

            // Engineering (white collar, smaller)
            (engDesign,      dirDesign,      6, "Design Engineer",       "6", false),
            (engProcess,     dirProcess,     5, "Process Engineer",      "6", false),
            (engProjects,    dirProjects,    8, "Project Engineer",      "6", false),

            // Finance (white collar)
            (finAccounts,    dirAccounts,    6, "Accountant",            "5", false),
            (finPayroll,     dirPayroll,     4, "Payroll Administrator", "4", false),
            (finProcure,     dirProcure,     5, "Buyer",                 "4", true),

            // HR
            (hrRecruitment,  dirRecruit,     3, "Recruiter",             "4", false),
            (hrTraining,     dirTraining,    4, "Training Facilitator",  "4", true),
            (hrAdmin,        dirHrAdmin,     3, "HR Administrator",      "3", false),

            // Safety (field — blue collar)
            (safetyField,    dirFieldSafety,14, "Safety Officer",        "4", true),
            (safetyEnv,      dirEnvComp,     4, "Environmental Officer", "5", true),

            // Logistics (mix)
            (logWarehouse,   dirWarehouse,  22, "Warehouse Worker",      "2", true),
            (logTransport,   dirTransport,  20, "Driver",                "2", true),
            (logImport,      dirImport,      4, "Logistics Coordinator", "4", true),

            // IT (white collar, small)
            (itInfra,        dirInfra,       5, "IT Support Technician", "4", false),
            (itDev,          dirDev,         4, "Software Developer",    "5", false),

            // Commercial (white collar)
            (commSales,      dirSales,      10, "Sales Representative",  "4", false),
            (commMarketing,  dirMkt,         5, "Marketing Coordinator", "4", false),
            (commCustServ,   dirCustSvc,     8, "Customer Service Agent","3", true),
        };

        // Add some team leads / senior workers in bigger departments
        var seniorConfig = new (Department dept, Employee mgr, int count, string title, string level, bool blueCollar)[]
        {
            (shift1Packing,  leadPacking,    2, "Senior Packing Operator",   "3", true),
            (shift1Assembly, leadAssembly,   2, "Senior Assembly Operator",  "3", true),
            (plantAShift2,   supShift2,      3, "Senior Operator",           "3", true),
            (plantAShift3,   supShift3,      3, "Senior Operator",           "3", true),
            (plantBDay,      supPlantBDay,   3, "Senior Plant Operator",     "3", true),
            (plantBNight,    supPlantBNight,  3, "Senior Plant Operator",    "3", true),
            (logWarehouse,   dirWarehouse,    2, "Warehouse Supervisor",     "4", true),
            (logTransport,   dirTransport,    2, "Fleet Supervisor",         "4", true),
            (commSales,      dirSales,        2, "Senior Sales Rep",         "5", false),
            (engProjects,    dirProjects,     2, "Senior Project Engineer",  "7", false),
        };

        var allBulk = bulkConfig.Concat(seniorConfig);

        foreach (var (dept, mgr, count, title, level, blueCollar) in allBulk)
        {
            for (int i = 0; i < count; i++)
            {
                bool isMale = rand.Next(2) == 0;
                var first = isMale ? PickMale() : PickFemale();
                var last = PickLast();
                var channel = blueCollar ? PreferredChannel.WhatsApp : PreferredChannel.Web;

                // Small crossover: ~5% of blue collar use web; ~5% of white collar prefer WhatsApp
                if (blueCollar && rand.Next(20) < 1) channel = PreferredChannel.Web;
                if (!blueCollar && rand.Next(20) < 1) channel = PreferredChannel.WhatsApp;

                // A few managers sprinkled in bigger teams (every ~15 workers gets a team lead)
                var role = Role.Employee;
                if (count >= 15 && i > 0 && i % 15 == 0)
                    role = Role.Employee | Role.Manager;

                MakeEmployee(first, last, title, level, dept, mgr, role, channel);
            }
        }

        // ── Some inactive employees ───────────────────────────────────────
        for (int i = 0; i < 20; i++)
        {
            bool isMale = rand.Next(2) == 0;
            var first = isMale ? PickMale() : PickFemale();
            var last = PickLast();
            var dept = allDepartments[rand.Next(allDepartments.Count)];
            var emp = MakeEmployee(first, last, "Former Employee", "2", dept, null,
                Role.Employee, PreferredChannel.WhatsApp);
            emp.Status = EmployeeStatus.Inactive;
        }

        // Save all employees
        context.Employees.AddRange(allEmployees);
        await context.SaveChangesAsync();

        // ── Set department heads ──────────────────────────────────────────
        foreach (var (deptId, head) in departmentHeads)
        {
            var dept = allDepartments.First(d => d.Id == deptId);
            dept.HeadId = head.Id;
        }
        await context.SaveChangesAsync();

        // ── Sample goals ──────────────────────────────────────────────────
        var goal1 = new Goal
        {
            Title = "Ship PMS Phase 1", Status = GoalStatus.Active,
            Type = GoalType.Team, EmployeeId = vpEng.Id,
            DueDate = DateTime.Parse("2026-04-03").ToUniversalTime(),
            KeyResults =
            {
                new KeyResult { Title = "Foundation complete", TargetValue = 100, CurrentValue = 0 },
                new KeyResult { Title = "Goals module live", TargetValue = 100, CurrentValue = 0 }
            }
        };

        var goal2 = new Goal
        {
            Title = "Reduce safety incidents by 30%", Status = GoalStatus.Active,
            Type = GoalType.Team, EmployeeId = vpSafety.Id,
            DueDate = DateTime.Parse("2026-06-30").ToUniversalTime(),
            KeyResults =
            {
                new KeyResult { Title = "Complete safety audit", TargetValue = 100, CurrentValue = 40 },
                new KeyResult { Title = "Train all shift supervisors", TargetValue = 7, CurrentValue = 3 }
            }
        };

        var goal3 = new Goal
        {
            Title = "Achieve ISO 14001 certification", Status = GoalStatus.Active,
            Type = GoalType.Individual, EmployeeId = dirEnvComp.Id,
            DueDate = DateTime.Parse("2026-09-30").ToUniversalTime(),
            ManualProgress = 15
        };

        context.Goals.AddRange(goal1, goal2, goal3);
        await context.SaveChangesAsync();
    }
}
