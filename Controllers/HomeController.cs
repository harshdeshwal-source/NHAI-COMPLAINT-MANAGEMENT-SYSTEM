using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using Complaint_management_system.Models;
using System;
using System.IO; // 🚨 ADDED: Required for saving files
using Microsoft.AspNetCore.Http; // 🚨 ADDED: Required for IFormFile
using Microsoft.AspNetCore.Hosting; // 🚨 ADDED: Required for IWebHostEnvironment

namespace Complaint_management_system.Controllers
{
    public class HomeController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly string? _connectionString;
        private readonly IWebHostEnvironment _env; // 🚨 ADDED THIS LINE

        // 🚨 UPDATED CONSTRUCTOR TO ACCEPT IWebHostEnvironment
        public HomeController(IConfiguration configuration, IWebHostEnvironment env)
        {
            _configuration = configuration;
            _connectionString = _configuration.GetConnectionString("DefaultConnection");
            _env = env; // 🚨 SAVED IT HERE
        }

        // ==========================================
        // 1. CITIZEN PORTAL (Submit Data)
        // ==========================================

        public IActionResult Index()
        {
            return View(); // Loads the Citizen form
        }
        [HttpPost]
        public IActionResult Submit(Complaint model, IFormFile imageFile)
        {
            try
            {
                string currentUser = HttpContext.Session.GetString("User");
                if (string.IsNullOrEmpty(currentUser)) return RedirectToAction("Login");

                // 1. Handle the Image File Safely
                string imagePath = null;
                if (imageFile != null && imageFile.Length > 0)
                {
                    // Use _env to safely find the wwwroot folder
                    string webRootPath = _env.WebRootPath;

                    // Failsafe just in case _env is empty
                    if (string.IsNullOrEmpty(webRootPath))
                    {
                        webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                    }

                    string uploadsFolder = Path.Combine(webRootPath, "uploads");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    // Save the file
                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + imageFile.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        imageFile.CopyTo(fileStream);
                    }

                    imagePath = "/uploads/" + uniqueFileName;
                }

                // 2. Generate Tracking Number
                string generatedTrackingNo = "NHAI-" + DateTime.Now.ToString("yyyyMMdd-HHmm");

                // 3. Save to Database
                using (SqlConnection con = new SqlConnection(_connectionString))
                {
                    string query = @"INSERT INTO Complaints 
                            (TrackingNo, HighwayNo, Category, Location, Description, Status, SubmittedAt, SubmittedBy, ImagePath) 
                            VALUES (@track, @h, @c, @l, @d, 'Pending', GETDATE(), @user, @img)";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@track", generatedTrackingNo);
                        cmd.Parameters.AddWithValue("@h", model.HighwayNo);
                        cmd.Parameters.AddWithValue("@c", model.Category);
                        cmd.Parameters.AddWithValue("@l", model.Location);
                        cmd.Parameters.AddWithValue("@d", model.Description);
                        cmd.Parameters.AddWithValue("@user", currentUser);

                        if (imagePath != null)
                            cmd.Parameters.AddWithValue("@img", imagePath);
                        else
                            cmd.Parameters.AddWithValue("@img", DBNull.Value);

                        con.Open();
                        cmd.ExecuteNonQuery();
                    }
                }

                return RedirectToAction("MyComplaints");
            }
            catch (Exception ex)
            {
                return Content("CRASH REPORT: " + ex.Message);
            }
        }

        // ==========================================
        // 2. ADMIN PORTAL (Read Data)
        // ==========================================

        // ==========================================
        // 2. ADMIN PORTAL (Read & Assign Data)
        // ==========================================

        public IActionResult Admin()
        {
            // 1. GATEKEEPER: Check if they are logged in AND if they are an Admin
            string currentRole = HttpContext.Session.GetString("Role");

            if (string.IsNullOrEmpty(currentRole) || currentRole != "Admin")
            {
                // If they aren't an admin, kick them back to the login page immediately!
                return RedirectToAction("Login");

            }

            List<Complaint> complaintList = new List<Complaint>();
            List<HighwayStat> stats = new List<HighwayStat>();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                // 1. Fetch all complaints
                string query = @"SELECT c.*, o.OfficerName 
                         FROM Complaints c 
                         LEFT JOIN Officers o ON c.AssignedOfficerID = o.OfficerID 
                         ORDER BY c.SubmittedAt DESC";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            complaintList.Add(new Complaint
                            {
                                ComplaintID = Convert.ToInt32(reader["ComplaintID"]),
                                TrackingNo = reader["TrackingNo"].ToString(),
                                HighwayNo = reader["HighwayNo"].ToString(),
                                Category = reader["Category"].ToString(),
                                Location = reader["Location"].ToString(),
                                Description = reader["Description"].ToString(),
                                Status = reader["Status"].ToString(),
                                SubmittedAt = Convert.ToDateTime(reader["SubmittedAt"]),
                                AssignedOfficerName = reader["OfficerName"] != DBNull.Value ? reader["OfficerName"].ToString() : "Unassigned"
                            });
                        }
                    }
                }

                // 2. Fetch Dashboard Summary Counts (Replacing the hardcoded numbers)
                ViewBag.Total = new SqlCommand("SELECT COUNT(*) FROM Complaints", con).ExecuteScalar();
                ViewBag.Pending = new SqlCommand("SELECT COUNT(*) FROM Complaints WHERE Status='Pending'", con).ExecuteScalar();
                ViewBag.InProgress = new SqlCommand("SELECT COUNT(*) FROM Complaints WHERE Status='In Progress'", con).ExecuteScalar();
                ViewBag.Resolved = new SqlCommand("SELECT COUNT(*) FROM Complaints WHERE Status='Resolved'", con).ExecuteScalar();

                // 3. Fetch Highway Statistics
                string statQuery = "SELECT HighwayNo, COUNT(*) as Count FROM Complaints GROUP BY HighwayNo";
                using (SqlCommand statCmd = new SqlCommand(statQuery, con))
                {
                    using (SqlDataReader statReader = statCmd.ExecuteReader())
                    {
                        while (statReader.Read())
                        {
                            stats.Add(new HighwayStat
                            {
                                HighwayNo = statReader["HighwayNo"].ToString(),
                                Count = Convert.ToInt32(statReader["Count"])
                            });
                        }
                    }
                }
            }

            ViewBag.HighwayStats = stats;
            return View(complaintList);
        }
        // NEW METHOD: This handles the Admin assigning/reassigning an officer
        [HttpPost]
        public IActionResult AssignOfficer(int complaintId, int officerId)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                // Update the complaint with the new officer and change status to 'In Progress'
                string query = "UPDATE Complaints SET AssignedOfficerID = @OfficerId, Status = 'In Progress' WHERE ComplaintID = @CompId";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@OfficerId", officerId);
                    cmd.Parameters.AddWithValue("@CompId", complaintId);
                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            return Json(new { success = true });
        }

       
        // ==========================================
        // 3. OFFICER PORTAL (Update Data)
        // ==========================================

        // ==========================================
        // 3. OFFICER PORTAL (Read & Update Data)
        // ==========================================

        public IActionResult Officer(int? officerId)
{
    // 1. GATEKEEPER: Check if the officer is logged in via Session
    string loggedInOfficerId = HttpContext.Session.GetString("OfficerId");

    if (string.IsNullOrEmpty(loggedInOfficerId))
    {
        return RedirectToAction("OfficerLogin");
    }

    int id = officerId ?? int.Parse(loggedInOfficerId);
    ViewBag.CurrentOfficerId = id;

    List<Complaint> activeComplaints = new List<Complaint>();
    List<Complaint> resolvedComplaints = new List<Complaint>(); // NEW: List for completed tasks

    using (SqlConnection con = new SqlConnection(_connectionString))
    {
        con.Open(); // Open connection once for all queries

        // 1. Get the officer's name
        string nameQuery = "SELECT OfficerName FROM Officers WHERE OfficerID = @Id";
        using (SqlCommand nameCmd = new SqlCommand(nameQuery, con))
        {
            nameCmd.Parameters.AddWithValue("@Id", id);
            ViewBag.OfficerName = nameCmd.ExecuteScalar()?.ToString();
        }

        // 2. Fetch ACTIVE Tasks (Pending, In Progress)
        string activeQuery = "SELECT * FROM Complaints WHERE Status IN ('Pending', 'In Progress') AND AssignedOfficerID = @Id ORDER BY SubmittedAt ASC";
        using (SqlCommand cmd = new SqlCommand(activeQuery, con))
        {
            cmd.Parameters.AddWithValue("@Id", id);
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    activeComplaints.Add(new Complaint
                    {
                        ComplaintID = Convert.ToInt32(reader["ComplaintID"]),
                        TrackingNo = reader["TrackingNo"].ToString(),
                        HighwayNo = reader["HighwayNo"].ToString(),
                        Category = reader["Category"].ToString(),
                        Location = reader["Location"].ToString(),
                        Description = reader["Description"].ToString(),
                        Status = reader["Status"].ToString(),
                        
                    });
                }
            }
        }

        // 3. NEW: Fetch RESOLVED Tasks
        string resolvedQuery = "SELECT * FROM Complaints WHERE Status = 'Resolved' AND AssignedOfficerID = @Id ORDER BY ResolvedAt DESC";
        using (SqlCommand resCmd = new SqlCommand(resolvedQuery, con))
        {
            resCmd.Parameters.AddWithValue("@Id", id);
            using (SqlDataReader reader = resCmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    resolvedComplaints.Add(new Complaint
                    {
                        ComplaintID = Convert.ToInt32(reader["ComplaintID"]),
                        TrackingNo = reader["TrackingNo"].ToString(),
                        HighwayNo = reader["HighwayNo"].ToString(),
                        Category = reader["Category"].ToString(),
                        Location = reader["Location"].ToString(),
                        Description = reader["Description"].ToString(),
                        Status = reader["Status"].ToString()
                    });
                }
            }
        }
    }

    // Save the resolved tasks to the ViewBag so the HTML can read it
    ViewBag.ResolvedTasks = resolvedComplaints; 

    // Send the active tasks as the main model
    return View(activeComplaints);
}

        [HttpPost]
        public IActionResult ResolveComplaint(int id, string remarks)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string query = @"UPDATE Complaints 
                          SET Status = 'Resolved', ResolvedAt = GETDATE(), Remarks = @Remarks 
                          WHERE ComplaintID = @Id";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.Parameters.AddWithValue("@Remarks", (object)remarks ?? DBNull.Value);
                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            return Json(new { success = true });
        }
        public IActionResult Details(int id)
        {
            Complaint complaint = null;

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string query = @"SELECT c.*, o.OfficerName 
                         FROM Complaints c 
                         LEFT JOIN Officers o ON c.AssignedOfficerID = o.OfficerID 
                         WHERE c.ComplaintID = @Id";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    con.Open();
                    SqlDataReader reader = cmd.ExecuteReader();
                    if (reader.Read())
                    {
                        complaint = new Complaint
                        {
                            ComplaintID = Convert.ToInt32(reader["ComplaintID"]),
                            TrackingNo = reader["TrackingNo"].ToString(),
                            HighwayNo = reader["HighwayNo"].ToString(),
                            Category = reader["Category"].ToString(),
                            Location = reader["Location"].ToString(),
                            Description = reader["Description"].ToString(),
                            Status = reader["Status"].ToString(),
                            SubmittedAt = Convert.ToDateTime(reader["SubmittedAt"]),
                            AssignedOfficerName = reader["OfficerName"] != DBNull.Value ? reader["OfficerName"].ToString() : "Unassigned",
                            ImagePath = reader["ImagePath"] != DBNull.Value ? reader["ImagePath"].ToString() : null,
                            Remarks = reader["Remarks"] != DBNull.Value ? reader["Remarks"].ToString() : null   // <-- this line
                        };
                    }
                }
            }
            return View(complaint);
        }
        public class HighwayStat
        {
            public string HighwayNo { get; set; }
            public int Count { get; set; }
        }

        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public IActionResult Login(string username, string password)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                // 1. We now ask the database for both Username AND Role
                string query = "SELECT Username, Role FROM Users WHERE Username=@u AND Password=@p";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@u", username);
                    cmd.Parameters.AddWithValue("@p", password);
                    con.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        // 2. If reader.Read() is true, the user typed the right password!
                        if (reader.Read())
                        {
                            string dbUser = reader["Username"].ToString();

                            // Handle NULL roles just in case, defaulting to Citizen
                            string dbRole = reader["Role"] != DBNull.Value ? reader["Role"].ToString() : "Citizen";

                            // 3. Save BOTH pieces of data into the active session
                            HttpContext.Session.SetString("User", dbUser);
                            HttpContext.Session.SetString("Role", dbRole);

                            // 4. THE MAGIC: Route them based on their Role!
                            if (dbRole == "Admin")
                            {
                                return RedirectToAction("Admin");
                            }
                            else
                            {
                                return RedirectToAction("MyComplaints");
                            }
                        }
                    }
                }
            }

            // If we get here, the password was wrong
            ViewBag.ErrorMessage = "Invalid Credentials";
            return View();
        }

        [HttpGet]
        public IActionResult Register() => View();

        [HttpPost]
        public IActionResult Register(string FirstName, string LastName, string Username, string Email,
                       string Contact, string Pincode, string Country, string State, string Password)
        {
            // TEMP DEBUG — remove once fixed
            System.Diagnostics.Debug.WriteLine($"FirstName='{FirstName}' LastName='{LastName}' Username='{Username}' Email='{Email}'");

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string query = @"INSERT INTO Users (FirstName, LastName, Username, Email, Contact, Pincode, Country, State, Password, Role) 
         VALUES (@fn, @ln, @u, @e, @c, @p, @co, @st, @pw, 'Citizen')";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@fn", (object)FirstName ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ln", (object)LastName ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@u", (object)Username ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@e", (object)Email ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@c", (object)Contact ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@p", (object)Pincode ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@co", (object)Country ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@st", (object)State ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@pw", (object)Password ?? DBNull.Value);

                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult OfficerLogin() => View();

        [HttpPost]
        public IActionResult OfficerLogin(string username, string password)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string query = "SELECT OfficerID FROM Officers WHERE Username=@u AND Password=@p";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@u", username);
                    cmd.Parameters.AddWithValue("@p", password);
                    con.Open();

                    var officerId = cmd.ExecuteScalar();
                    if (officerId != null)
                    {
                        // Store officer identity in session
                        HttpContext.Session.SetString("OfficerId", officerId.ToString());
                        return RedirectToAction("Officer", new { officerId = officerId });
                    }
                }
            }
            ViewBag.Error = "Invalid Officer Credentials";
            return View();
        }
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        public IActionResult MyComplaints()
        {
            string currentUser = HttpContext.Session.GetString("User");
            if (string.IsNullOrEmpty(currentUser)) return RedirectToAction("Login");

            List<Complaint> myComplaints = new List<Complaint>();
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                // IMPORTANT: WHERE Clause filters only for the current user
                string query = "SELECT * FROM Complaints WHERE SubmittedBy = @User ORDER BY SubmittedAt DESC";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@User", currentUser);
                    con.Open();
                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        myComplaints.Add(new Complaint
                        {
                            TrackingNo = reader["TrackingNo"].ToString(),
                            Category = reader["Category"].ToString(),
                            Status = reader["Status"].ToString(),
                            SubmittedAt = Convert.ToDateTime(reader["SubmittedAt"])
                        });
                    }
                }
            }
            return View(myComplaints);
        }

        public IActionResult OfficerLogout()
        {
            // Remove ONLY the officer's digital ticket
            HttpContext.Session.Remove("OfficerId");

            // Redirect straight back to the secure Officer Login page
            return RedirectToAction("OfficerLogin");
        }
    }
}