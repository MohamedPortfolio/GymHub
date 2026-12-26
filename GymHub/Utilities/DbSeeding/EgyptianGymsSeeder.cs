using GymHub.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GymHub.Utilities.DbSeeding
{
    /// <summary>
    /// Idempotently seeds a realistic set of Egyptian gyms together with their
    /// addresses, phones, social links, gallery images, sections, packages,
    /// coaches, store products and member reviews. Only missing gyms are added.
    /// </summary>
    public static class EgyptianGymsSeeder
    {
        private const string SectionStrengthImage = "e581e031-8666-4b44-9626-3cf28c4a7ecc.jpg";
        private const string SectionCardioImage = "e10bb063-1325-46f3-b210-5aed8807fb78.jpg";
        private const string SectionGroupImage = "fd911a76-634d-4477-a782-c9df94fd3525.jpg";
        private const string SectionPersonalImage = "e581e031-8666-4b44-9626-3cf28c4a7ecc.jpg";

        private const string CoachImage1 = "0595f754-b68d-4a6d-8ca6-a8121d670f88.jpg";
        private const string CoachImage2 = "14e78695-a41e-48d8-9bf5-023b198e48d6.jpg";
        private const string CoachImage3 = "95831d1c-3b74-4611-a18f-8fc227862d0a.jpg";

        // Real product photographs stored locally under wwwroot/GymAdmin/Images/Product.
        private const string ProductImageTShirt = "real-tshirt.jpg";
        private const string ProductImageHoodie = "real-hoodie.jpg";
        private const string ProductImageLeggings = "real-leggings.jpg";
        private const string ProductImageShaker = "real-shaker.jpg";
        private const string ProductImageWhey = "real-whey.jpg";
        private const string ProductImagePreWorkout = "real-preworkout.jpg";
        private const string ProductImageBands = "real-bands.jpg";
        private const string ProductImageGloves = "real-gloves.jpg";
        private const string ProductImageDumbbells = "real-dumbbells.jpg";
        private const string ProductImageDuffle = "real-duffle.jpg";
        private const string ProductImageBottle = "real-bottle.jpg";

        private static readonly Dictionary<string, string> ProductSecondaryImages = new(StringComparer.OrdinalIgnoreCase)
        {
            [ProductImageTShirt] = ProductImageHoodie,
            [ProductImageHoodie] = ProductImageTShirt,
            [ProductImageLeggings] = ProductImageLeggings,
            [ProductImageShaker] = ProductImageBottle,
            [ProductImageWhey] = ProductImagePreWorkout,
            [ProductImagePreWorkout] = ProductImageWhey,
            [ProductImageBands] = ProductImageDumbbells,
            [ProductImageGloves] = ProductImageBands,
            [ProductImageDumbbells] = ProductImageBands,
            [ProductImageDuffle] = ProductImageDuffle,
            [ProductImageBottle] = ProductImageShaker
        };

        private sealed record GymSeed(
            string Name,
            string Description,
            string Email,
            Governorate Governorate,
            string City,
            string Street,
            string[] Phones,
            string Facebook,
            string Instagram,
            string Twitter,
            decimal PriceFactor,
            double RatingTarget,
            string MainImage,
            string[] SubImages,
            int SectionOffset,
            int ProductOffset);

        private sealed record SectionTemplate(
            string Name,
            string Description,
            string Image,
            int BasePrice,
            string MonthlyTitle,
            string LongTitle,
            int LongDuration,
            int Invitation,
            int Freeze,
            int Massage,
            int Spa,
            int CoachBasePrice,
            string CoachSpecialty);

        private sealed record ProductTemplate(
            string Name,
            string Description,
            string Category,
            string Brand,
            decimal Price,
            int Stock,
            string Image,
            Size[] Sizes,
            Color[] Colors);

        private sealed record CoachSeed(string FirstName, string LastName, string Bio);

        private sealed record DemoMember(string FirstName, string LastName, string Email, string Phone, string Address);

        // Real, well-known Egyptian gym chains / clubs and their branches.
        // Contact details are representative sample values and can be edited from the admin area.
        private static readonly GymSeed[] Gyms =
        {
            new("Gold's Gym Maadi", "Flagship Gold's Gym branch in Maadi with premium strength and cardio floors, group classes and certified personal trainers. Open daily from 6 AM to midnight.",
                "maadi@goldsgym-egypt.com", Governorate.Cairo, "Maadi", "Road 9, Degla, Maadi",
                new[] { "+20 2 2525 4501", "+20 100 123 4501" },
                "https://www.facebook.com/GoldsGymEgypt", "https://www.instagram.com/goldsgymegypt", "https://x.com/goldsgymegypt",
                1.40m, 4.8, "seed-gym-1.jpg", new[] { "seed-gym-2.jpg", "seed-gym-5.jpg" }, 0, 0),

            new("Gold's Gym Zamalek", "Iconic Gold's Gym club on the Zamalek island with a fully equipped free-weight zone, cardio theatre and personal training studio.",
                "zamalek@goldsgym-egypt.com", Governorate.Cairo, "Zamalek", "26th of July Street, Zamalek",
                new[] { "+20 2 2735 4502", "+20 100 123 4502" },
                "https://www.facebook.com/GoldsGymEgypt", "https://www.instagram.com/goldsgymegypt", "https://x.com/goldsgymegypt",
                1.40m, 4.7, "seed-gym-2.jpg", new[] { "seed-gym-5.jpg", "seed-gym-6.jpg" }, 1, 2),

            new("Gold's Gym Heliopolis", "Gold's Gym Heliopolis offers a spacious strength floor, spinning studio and functional training area in the heart of Korba.",
                "heliopolis@goldsgym-egypt.com", Governorate.Cairo, "Heliopolis", "Al-Ahram Street, Korba, Heliopolis",
                new[] { "+20 2 2418 4503", "+20 100 123 4503" },
                "https://www.facebook.com/GoldsGymEgypt", "https://www.instagram.com/goldsgymegypt", "https://x.com/goldsgymegypt",
                1.40m, 4.6, "seed-gym-5.jpg", new[] { "seed-gym-1.jpg", "seed-gym-3.jpg" }, 2, 4),

            new("Gold's Gym Sheikh Zayed", "Gold's Gym Sheikh Zayed is a premium fitness destination in Beverly Hills with the latest Technogym equipment and luxury locker rooms.",
                "sheikhzayed@goldsgym-egypt.com", Governorate.Giza, "Sheikh Zayed City", "Beverly Hills Compound, Sheikh Zayed",
                new[] { "+20 2 3851 4504", "+20 100 123 4504" },
                "https://www.facebook.com/GoldsGymEgypt", "https://www.instagram.com/goldsgymegypt", "https://x.com/goldsgymegypt",
                1.35m, 4.7, "seed-gym-1.jpg", new[] { "seed-gym-4.jpg", "seed-gym-6.jpg" }, 3, 6),

            new("Gold's Gym Alexandria", "Gold's Gym Alexandria brings the Gold's experience to Smouha with a large strength area, cardio zone and dedicated ladies' hours.",
                "alexandria@goldsgym-egypt.com", Governorate.Alexandria, "Alexandria", "Victor Emmanuel Square, Smouha",
                new[] { "+20 3 424 4505", "+20 100 123 4505" },
                "https://www.facebook.com/GoldsGymEgypt", "https://www.instagram.com/goldsgymegypt", "https://x.com/goldsgymegypt",
                1.30m, 4.5, "seed-gym-2.jpg", new[] { "seed-gym-1.jpg", "seed-gym-5.jpg" }, 4, 8),

            new("Armada Fitness Club New Cairo", "Armada Fitness Club in the Fifth Settlement combines a state-of-the-art gym, a wide range of group classes and one-on-one coaching in a modern setting.",
                "newcairo@armadafitness.com", Governorate.Cairo, "New Cairo", "90th Street, Fifth Settlement, New Cairo",
                new[] { "+20 2 2565 7101", "+20 101 123 7101" },
                "https://www.facebook.com/ArmadaFitnessClub", "https://www.instagram.com/armadafitnessclub", "https://x.com/armadafitness",
                1.35m, 4.7, "seed-gym-3.jpg", new[] { "seed-gym-4.jpg", "seed-gym-1.jpg" }, 1, 1),

            new("Armada Fitness Club Sheikh Zayed", "Armada Fitness Club Sheikh Zayed features a fully equipped gym, functional turf zone, spin studio and a relaxing spa for post-workout recovery.",
                "sheikhzayed@armadafitness.com", Governorate.Giza, "Sheikh Zayed City", "Waslet Dahshur Road, Sheikh Zayed",
                new[] { "+20 2 3855 7102", "+20 101 123 7102" },
                "https://www.facebook.com/ArmadaFitnessClub", "https://www.instagram.com/armadafitnessclub", "https://x.com/armadafitness",
                1.30m, 4.6, "seed-gym-4.jpg", new[] { "seed-gym-3.jpg", "seed-gym-5.jpg" }, 2, 3),

            new("Wadi Degla Club Maadi", "Wadi Degla Club in Zahraa El Maadi offers a complete sports club experience with a modern gym, swimming pools, courts and a wide choice of fitness classes.",
                "maadi@wadideglaclubs.com", Governorate.Cairo, "Maadi", "Wadi Degla Road, Zahraa El Maadi",
                new[] { "+20 2 2704 8101", "+20 102 123 8101" },
                "https://www.facebook.com/WadiDeglaClubs", "https://www.instagram.com/wadideglaclubs", "https://x.com/wadideglaclubs",
                1.20m, 4.5, "seed-gym-6.jpg", new[] { "seed-gym-2.jpg", "seed-gym-3.jpg" }, 3, 5),

            new("Wadi Degla Club New Cairo", "Wadi Degla Club New Cairo is a family sports club with an extensive gym floor, group exercise studios and dedicated coaches for all fitness levels.",
                "newcairo@wadideglaclubs.com", Governorate.Cairo, "New Cairo", "90th Street, Lotus, New Cairo",
                new[] { "+20 2 2535 8102", "+20 102 123 8102" },
                "https://www.facebook.com/WadiDeglaClubs", "https://www.instagram.com/wadideglaclubs", "https://x.com/wadideglaclubs",
                1.20m, 4.4, "seed-gym-6.jpg", new[] { "seed-gym-4.jpg", "seed-gym-1.jpg" }, 0, 7),

            new("Wadi Degla Club Alexandria", "Wadi Degla Club Alexandria on the North Coast road offers a beachside sports club atmosphere with a full gym, fitness classes and recovery facilities.",
                "alexandria@wadideglaclubs.com", Governorate.Alexandria, "Alexandria", "Alexandria - Marsa Matrouh Road, King Mariout",
                new[] { "+20 3 448 8103", "+20 102 123 8103" },
                "https://www.facebook.com/WadiDeglaClubs", "https://www.instagram.com/wadideglaclubs", "https://x.com/wadideglaclubs",
                1.15m, 4.3, "seed-gym-4.jpg", new[] { "seed-gym-6.jpg", "seed-gym-2.jpg" }, 1, 9),

            new("Platinum Gym Mohandessin", "Platinum Gym Mohandessin delivers a premium fitness experience with high-end equipment, spacious studios and expert personal trainers.",
                "mohandessin@platinumgym-egypt.com", Governorate.Giza, "Mohandessin", "Gameat El Dowal El Arabeya Street, Mohandessin",
                new[] { "+20 2 3303 9201", "+20 100 223 9201" },
                "https://www.facebook.com/PlatinumGymEgypt", "https://www.instagram.com/platinumgymegypt", "https://x.com/platinumgymeg",
                1.25m, 4.4, "seed-gym-5.jpg", new[] { "seed-gym-2.jpg", "seed-gym-6.jpg" }, 2, 2),

            new("Platinum Gym New Cairo", "Platinum Gym New Cairo combines modern design with a comprehensive strength and cardio offering, plus a dedicated functional training zone.",
                "newcairo@platinumgym-egypt.com", Governorate.Cairo, "New Cairo", "South Teseen Street, Fifth Settlement, New Cairo",
                new[] { "+20 2 2565 9202", "+20 100 223 9202" },
                "https://www.facebook.com/PlatinumGymEgypt", "https://www.instagram.com/platinumgymegypt", "https://x.com/platinumgymeg",
                1.25m, 4.3, "seed-gym-3.jpg", new[] { "seed-gym-5.jpg", "seed-gym-4.jpg" }, 3, 4),

            new("Smash Sporting Club", "Smash Sporting Club in Sheikh Zayed is a lively family club featuring a large gym, group fitness classes, padel courts and swimming pools.",
                "info@smashclubs.com", Governorate.Giza, "Sheikh Zayed City", "Smash Sporting Club, Sheikh Zayed City",
                new[] { "+20 2 3850 3301", "+20 100 323 3301" },
                "https://www.facebook.com/SmashSportingClub", "https://www.instagram.com/smashsportingclub", "https://x.com/smashclubs",
                1.15m, 4.4, "seed-gym-4.jpg", new[] { "seed-gym-6.jpg", "seed-gym-3.jpg" }, 0, 6),

            new("Cairo Athletic Club", "Cairo Athletic Club in Heliopolis is one of Egypt's historic sporting clubs, offering a well-equipped gym, group classes and professional coaching.",
                "gym@cairoathleticclub.com", Governorate.Cairo, "Heliopolis", "Othman Ibn Affan Street, Heliopolis",
                new[] { "+20 2 2417 4401", "+20 100 423 4401" },
                "https://www.facebook.com/CairoAthleticClub", "https://www.instagram.com/cairoathleticclub", "https://x.com/cacclub",
                1.20m, 4.3, "seed-gym-6.jpg", new[] { "seed-gym-5.jpg", "seed-gym-1.jpg" }, 1, 0),

            new("Palm Hills Club", "Palm Hills Club in 6th of October offers an upscale health club with a spacious gym, personal training, spa and premium group classes.",
                "gym@palmhillsclub.com", Governorate.Giza, "6th of October City", "Palm Hills Resort, 6th of October City",
                new[] { "+20 2 3827 5501", "+20 100 523 5501" },
                "https://www.facebook.com/PalmHillsClub", "https://www.instagram.com/palmhillsclub", "https://x.com/palmhillsclub",
                1.35m, 4.6, "seed-gym-5.jpg", new[] { "seed-gym-3.jpg", "seed-gym-6.jpg" }, 2, 1),

            new("Al Ahly Sporting Club - Gezira Gym", "The fitness centre of Al Ahly Sporting Club on El Gezira Island, with strength and cardio facilities, group classes and personal training for members.",
                "gym@alahlyclub.com", Governorate.Cairo, "Zamalek", "Al Ahly Sporting Club, El Gezira, Zamalek",
                new[] { "+20 2 2735 6601", "+20 100 623 6601" },
                "https://www.facebook.com/AlAhlyClub", "https://www.instagram.com/alahlyclub", "https://x.com/alahlyclub",
                1.10m, 4.5, "seed-gym-2.jpg", new[] { "seed-gym-1.jpg", "seed-gym-5.jpg" }, 3, 3),

            new("Zamalek Sporting Club - Mit Okba Gym", "Zamalek Sporting Club's Mit Okba gym provides members with a fully equipped fitness floor, group classes and personal coaching in a classic club setting.",
                "gym@zamalekclub.com", Governorate.Giza, "Mit Okba", "Zamalek Sporting Club, Mit Okba, Giza",
                new[] { "+20 2 3302 7701", "+20 100 723 7701" },
                "https://www.facebook.com/ZamalekClub", "https://www.instagram.com/zamalekclub", "https://x.com/zamalekclub",
                1.10m, 4.2, "seed-gym-1.jpg", new[] { "seed-gym-2.jpg", "seed-gym-6.jpg" }, 0, 8)
        };

        private static readonly SectionTemplate[] SectionTemplates =
        {
            new("Strength & Free Weights", "Fully equipped free-weight zone with squat racks, Olympic benches, dumbbells up to 60 kg and plate-loaded machines.",
                SectionStrengthImage, 900, "Monthly Strength", "3-Month Strength", 90, 1, 3, 0, 0, 1200, "Strength & Conditioning Coach"),
            new("Cardio & Functional Fitness", "Treadmills, ellipticals, rowing machines, stair climbers and a functional training area for HIIT and mobility work.",
                SectionCardioImage, 800, "Monthly Cardio", "6-Month Cardio", 180, 2, 5, 0, 1, 1000, "Cardio & HIIT Coach"),
            new("Group Fitness Classes", "Spinning, Zumba, yoga, pilates and HIIT sessions led by certified instructors throughout the day.",
                SectionGroupImage, 650, "Monthly Group Classes", "3-Month Group Classes", 90, 1, 2, 0, 0, 850, "Group Fitness Instructor"),
            new("Personal Training", "One-on-one coaching tailored to your goals, including a full fitness assessment and a personalised training plan.",
                SectionPersonalImage, 2400, "PT Starter - 8 Sessions", "PT Elite - 12 Sessions", 30, 1, 0, 1, 0, 1500, "Certified Personal Trainer")
        };

        private static readonly CoachSeed[] Coaches =
        {
            new("Karim", "Mostafa", "Certified strength and conditioning coach with 10 years of experience in powerlifting and athletic performance."),
            new("Mona", "Adel", "Women's fitness specialist focused on fat loss, toning and building sustainable healthy habits."),
            new("Sara", "Ibrahim", "Group fitness instructor certified in spinning, Zumba and HIIT with a passion for energetic classes."),
            new("Omar", "Khaled", "Functional training and CrossFit coach helping members build mobility, endurance and strength."),
            new("Hassan", "Ali", "Bodybuilding coach and nutrition advisor with over 12 years of competition preparation experience."),
            new("Mariam", "Youssef", "Pilates and yoga instructor focused on posture, core strength and injury prevention."),
            new("Youssef", "Tarek", "Personal trainer specialising in weight loss, boxing conditioning and athletic performance."),
            new("Dina", "Samir", "Cardio and dance fitness coach who brings high-energy sessions to every group class."),
            new("Ahmed", "Fathy", "Rehabilitation and mobility specialist helping members return to training safely."),
            new("Nour", "El Din", "Certified spinning and endurance coach preparing members for races and improving stamina.")
        };

        private static readonly ProductTemplate[] ProductTemplates =
        {
            new("Performance Training T-Shirt", "Breathable, sweat-wicking training t-shirt made from lightweight quick-dry fabric for intense workouts.",
                "Apparel", "Nike", 450m, 25, ProductImageTShirt,
                new[] { Size.Small, Size.Medium, Size.Large, Size.XLarge }, new[] { Color.Black, Color.White, Color.Blue }),
            new("Classic Pullover Hoodie", "Soft fleece pullover hoodie with a relaxed fit, perfect for warm-ups and post-workout rest days.",
                "Apparel", "Adidas", 950m, 18, ProductImageHoodie,
                new[] { Size.Medium, Size.Large, Size.XLarge, Size.XXLarge }, new[] { Color.Black, Color.Gray }),
            new("Seamless Training Leggings", "High-waisted seamless leggings with four-way stretch and squat-proof fabric for maximum comfort.",
                "Apparel", "GymShark", 780m, 20, ProductImageLeggings,
                new[] { Size.Small, Size.Medium, Size.Large }, new[] { Color.Black, Color.Purple }),
            new("Pro Shaker Bottle 700ml", "Leak-proof shaker bottle with a stainless steel mixing ball and a secure flip-top lid.",
                "Accessories", "Optimum Nutrition", 280m, 60, ProductImageShaker,
                Array.Empty<Size>(), new[] { Color.Black, Color.Blue, Color.Red }),
            new("Whey Protein Isolate 2kg", "Premium whey protein isolate delivering 27 g of protein per serving to support muscle recovery and growth.",
                "Supplements", "Optimum Nutrition", 2450m, 15, ProductImageWhey,
                Array.Empty<Size>(), Array.Empty<Color>()),
            new("Pre-Workout Explosive 300g", "High-energy pre-workout formula with caffeine, creatine and beta-alanine for explosive training sessions.",
                "Supplements", "Myprotein", 690m, 25, ProductImagePreWorkout,
                Array.Empty<Size>(), Array.Empty<Color>()),
            new("Resistance Bands Set", "Set of five durable latex resistance bands with different strengths, a carry bag and an exercise guide.",
                "Accessories", "Myprotein", 390m, 40, ProductImageBands,
                Array.Empty<Size>(), Array.Empty<Color>()),
            new("Lifting Gloves", "Padded workout gloves with wrist support and breathable mesh for a secure grip on heavy lifts.",
                "Accessories", "Under Armour", 420m, 30, ProductImageGloves,
                new[] { Size.Small, Size.Medium, Size.Large }, new[] { Color.Black, Color.Gray }),
            new("Adjustable Dumbbell Set 20kg", "Space-saving adjustable dumbbell set with quick-change weight plates, ideal for home and gym training.",
                "Equipment", "Force USA", 3200m, 8, ProductImageDumbbells,
                Array.Empty<Size>(), Array.Empty<Color>()),
            new("Gym Duffle Bag", "Spacious sports duffle bag with a separate shoe compartment, water-resistant fabric and padded shoulder strap.",
                "Accessories", "Puma", 750m, 22, ProductImageDuffle,
                Array.Empty<Size>(), new[] { Color.Black, Color.Blue }),
            new("Sports Water Bottle 1L", "Large BPA-free sports water bottle with a time marker and a leak-proof cap to keep you hydrated all workout.",
                "Accessories", "Nike", 320m, 45, ProductImageBottle,
                Array.Empty<Size>(), new[] { Color.Black, Color.Blue, Color.Red })
        };

        private static readonly DemoMember[] DemoMembers =
        {
            new("Omar", "Hassan", "omar.hassan@gymhub-demo.local", "01000001001", "Nasr City, Cairo"),
            new("Nour", "Adel", "nour.adel@gymhub-demo.local", "01000001002", "Dokki, Giza"),
            new("Ahmed", "Samir", "ahmed.samir@gymhub-demo.local", "01000001003", "Heliopolis, Cairo"),
            new("Mariam", "Khaled", "mariam.khaled@gymhub-demo.local", "01000001004", "Smouha, Alexandria"),
            new("Youssef", "Tarek", "youssef.tarek@gymhub-demo.local", "01000001005", "New Cairo, Cairo"),
            new("Salma", "Mostafa", "salma.mostafa@gymhub-demo.local", "01000001006", "Sheikh Zayed, Giza"),
            new("Karim", "Nabil", "karim.nabil@gymhub-demo.local", "01000001007", "Maadi, Cairo"),
            new("Farah", "Sherif", "farah.sherif@gymhub-demo.local", "01000001008", "Zamalek, Cairo")
        };

        private static readonly string[] ReviewComments =
        {
            "Clean equipment, friendly staff, and the cardio area is rarely crowded. Great value for money!",
            "Amazing atmosphere and well-maintained machines. The coaches are always ready to help and give advice.",
            "Spacious gym with plenty of racks and dumbbells even at peak hours. Highly recommended.",
            "The group classes are energetic and the schedule fits perfectly around work.",
            "Locker rooms are spotless and the air conditioning is always on point. Really enjoy training here.",
            "Excellent strength area, though peak hours can get a bit busy. Overall a fantastic gym.",
            "Personal training sessions are worth every pound. I can already see progress after a few weeks.",
            "Modern equipment, helpful reception team, and a very motivating environment for beginners."
        };

        public static async Task SeedAsync(ApplicationDbContext context, ILogger logger)
        {
            var existingNames = await context.Gyms
                .AsNoTracking()
                .Select(g => g.Name)
                .ToListAsync();

            var existingSet = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);
            var pendingGyms = Gyms.Where(g => !existingSet.Contains(g.Name)).ToList();
            if (pendingGyms.Count == 0)
                return;

            await using var transaction = await context.Database.BeginTransactionAsync();
            try
            {
                // Each gym owns its own store categories and brands. BuildGym creates
                // them per gym, so nothing global is needed here.
                var newGyms = new List<(GymSeed Seed, Gym Gym)>();
                foreach (var seed in pendingGyms)
                {
                    var gym = BuildGym(seed);
                    context.Gyms.Add(gym);

                    // Also register the per-gym categories/brands explicitly so they are
                    // always inserted even if only reachable through product references.
                    foreach (var category in gym.Products.Select(p => p.Category).Distinct())
                        context.Categories.Add(category);
                    foreach (var brand in gym.Products.Select(p => p.Brand).Distinct())
                        context.Brands.Add(brand);

                    newGyms.Add((seed, gym));
                }

                await context.SaveChangesAsync();

                // Demo member profiles (no login) so seeded gyms have realistic ratings and reviews.
                var demoEmails = DemoMembers.Select(m => m.Email).ToArray();
                var membersByEmail = await context.Customers
                    .Where(c => c.Email != null && demoEmails.Contains(c.Email))
                    .ToDictionaryAsync(c => c.Email!, StringComparer.OrdinalIgnoreCase);

                foreach (var member in DemoMembers)
                {
                    if (membersByEmail.ContainsKey(member.Email))
                        continue;

                    var customer = new Customer
                    {
                        FName = member.FirstName,
                        LName = member.LastName,
                        Email = member.Email,
                        Phone = member.Phone,
                        Address = member.Address,
                        BirthDate = new DateOnly(1995, 1, 1),
                        Gender = Gender.Male,
                        JoinDate = DateTime.UtcNow.AddMonths(-8),
                        MainImage = "Default.png"
                    };
                    context.Customers.Add(customer);
                    membersByEmail[member.Email] = customer;
                }

                await context.SaveChangesAsync();

                var demoMembers = DemoMembers.Select(m => membersByEmail[m.Email]).ToList();
                var gymPosition = pendingGyms.Count;
                foreach (var (seed, gym) in newGyms)
                {
                    var gymIndex = Gyms.ToList().FindIndex(g => string.Equals(g.Name, seed.Name, StringComparison.OrdinalIgnoreCase));
                    var reviewCount = seed.RatingTarget >= 4.6 ? 4 : 3;
                    for (var i = 0; i < reviewCount; i++)
                    {
                        var member = demoMembers[(gymIndex + i) % demoMembers.Count];
                        var stars = StarsForTarget(seed.RatingTarget, i);
                        context.Reviews.Add(new Review
                        {
                            GymId = gym.Id,
                            CustomerId = member.Id,
                            Stars = stars,
                            Comment = ReviewComments[(gymIndex + i * 2) % ReviewComments.Length],
                            Status = true,
                            CreatedAt = DateTime.UtcNow.AddDays(-(gymIndex * 2 + i * 3 + 2)).AddHours(-gymIndex)
                        });
                    }
                }

                await context.SaveChangesAsync();
                await transaction.CommitAsync();

                logger.LogInformation(
                    "Seeded {Count} Egyptian gyms with their addresses, phones, social links, sections, packages, coaches, products and reviews.",
                    pendingGyms.Count);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Failed to seed Egyptian gyms.");
                throw;
            }
        }

        private static Gym BuildGym(GymSeed seed)
        {
            var gym = new Gym
            {
                Name = seed.Name,
                Description = seed.Description,
                Email = seed.Email,
                MainImage = seed.MainImage,
                SubImages = seed.SubImages.Select(src => new GymSubImage { SubImage = src }).ToList(),
                GymAddresses = new List<GymAddress>
                {
                    new()
                    {
                        Governorate = seed.Governorate,
                        City = seed.City,
                        Street = seed.Street
                    }
                },
                GymPhones = seed.Phones.Select(p => new GymPhone { Phone = p }).ToList(),
                GymSocialMedias = new List<GymSocialMedia>
                {
                    new()
                    {
                        Facebook = seed.Facebook,
                        Instagram = seed.Instagram,
                        Twitter = seed.Twitter
                    }
                }
            };

            // Add a second address for selected multi-branch style clubs.
            if (seed.Name is "Wadi Degla Club Maadi" or "Al Ahly Sporting Club - Gezira Gym")
            {
                gym.GymAddresses.Add(new GymAddress
                {
                    Governorate = Governorate.Cairo,
                    City = "New Cairo",
                    Street = "90th Street, Fifth Settlement"
                });
            }

            // Sections, packages and coaches.
            for (var s = 0; s < 3; s++)
            {
                var template = SectionTemplates[(seed.SectionOffset + s) % SectionTemplates.Length];
                var section = new Section
                {
                    Name = template.Name,
                    Description = template.Description,
                    MainImage = template.Image,
                    Packages = new List<Package>
                    {
                        new()
                        {
                            Title = template.MonthlyTitle,
                            Price = RoundPrice(template.BasePrice * seed.PriceFactor),
                            Status = true,
                            Duration = 30,
                            Invitation = template.Invitation,
                            Freeze = template.Freeze,
                            Massage = template.Massage,
                            Spa = template.Spa
                        },
                        new()
                        {
                            Title = template.LongTitle,
                            Price = RoundPrice(template.BasePrice * seed.PriceFactor * 2.65m),
                            Status = true,
                            Duration = template.LongDuration,
                            Invitation = template.Invitation + 1,
                            Freeze = template.Freeze + 3,
                            Massage = template.Massage + 1,
                            Spa = template.Spa + 1
                        }
                    },
                    Coaches = new List<Coach>()
                };

                var coachCount = template.Name == "Personal Training" ? 2 : 1;
                for (var c = 0; c < coachCount; c++)
                {
                    var coachIndex = (seed.SectionOffset + s * 2 + c) % Coaches.Length;
                    var coach = Coaches[coachIndex];
                    var imageIndex = (seed.SectionOffset + s + c) % 3;
                    section.Coaches.Add(new Coach
                    {
                        FName = coach.FirstName,
                        LName = coach.LastName,
                        Bio = coach.Bio,
                        Price = RoundPrice(template.CoachBasePrice * seed.PriceFactor),
                        MainImage = imageIndex == 0 ? CoachImage1 : imageIndex == 1 ? CoachImage2 : CoachImage3,
                        Status = true
                    });
                }

                gym.Sections.Add(section);
            }

            // Store products, with categories and brands owned by this gym.
            var gymCategories = new Dictionary<string, Category>(StringComparer.OrdinalIgnoreCase);
            var gymBrands = new Dictionary<string, Brand>(StringComparer.OrdinalIgnoreCase);
            for (var p = 0; p < 4; p++)
            {
                var template = ProductTemplates[(seed.ProductOffset + p) % ProductTemplates.Length];

                if (!gymCategories.TryGetValue(template.Category, out var category))
                {
                    category = new Category
                    {
                        Title = template.Category,
                        Status = true,
                        Gym = gym
                    };
                    gymCategories[template.Category] = category;
                }

                if (!gymBrands.TryGetValue(template.Brand, out var brand))
                {
                    brand = new Brand
                    {
                        Name = template.Brand,
                        Status = true,
                        MainImage = "Default.png",
                        Gym = gym
                    };
                    gymBrands[template.Brand] = brand;
                }

                var product = new Product
                {
                    Name = template.Name,
                    Description = template.Description,
                    Price = RoundPrice(template.Price * Math.Max(1m, seed.PriceFactor - 0.1m)),
                    Stock = template.Stock,
                    Status = true,
                    MainImage = template.Image,
                    Category = category,
                    Brand = brand,
                    Sizes = template.Sizes.Select(size => new ProductSize { Size = size }).ToList(),
                    Colors = template.Colors.Select(color => new ProductColor { Color = color }).ToList(),
                    SubImages = new List<ProductSubImage>
                    {
                        new() { SubImage = ProductSecondaryImages.GetValueOrDefault(template.Image, template.Image) }
                    }
                };
                gym.Products.Add(product);
            }

            return gym;
        }

        private static int StarsForTarget(double target, int index)
        {
            if (target >= 4.7) return index % 2 == 0 ? 5 : 5;
            if (target >= 4.6) return index % 2 == 0 ? 5 : 4;
            if (target >= 4.5) return index == 0 ? 5 : 4;
            if (target >= 4.4) return index == 0 ? 5 : (index == 1 ? 4 : 4);
            if (target >= 4.3) return index == 0 ? 4 : (index == 1 ? 5 : 4);
            return index % 2 == 0 ? 4 : 4;
        }

        private static decimal RoundPrice(decimal price) => Math.Round(price / 10m, MidpointRounding.AwayFromZero) * 10m;
    }
}
