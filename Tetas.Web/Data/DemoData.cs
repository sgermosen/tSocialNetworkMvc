namespace Tetas.Web.Data
{
    using Domain.Entities;
    using Domain.Helpers;
    using Helpers;
    using Infraestructure;
    using Microsoft.AspNetCore.Hosting;
    using Microsoft.AspNetCore.Http;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Repositories.Contracts;

    public class DemoData
    {
        private const string Mail = "@ejemplo.test";

        private readonly ApplicationDbContext _context;
        private readonly IUserHelper _users;
        private readonly IGroup _groups;
        private readonly IFileHelper _files;
        private readonly string _folder;
        private readonly DateTime _now = DateTime.UtcNow;

        public DemoData(ApplicationDbContext context, IUserHelper users, IGroup groups, IFileHelper files,
            IWebHostEnvironment environment)
        {
            _context = context;
            _users = users;
            _groups = groups;
            _files = files;
            _folder = Path.Combine(environment.ContentRootPath, "Data", "Demo");
        }

        public async Task CreateAsync(string password)
        {
            if (await _users.GetUserByEmailAsync($"marta{Mail}") != null)
            {
                Console.WriteLine("Los datos de demostración ya existen. Borra App_Data si quieres empezar de cero.");
                return;
            }

            password ??= $"Tiza-{RandomNumberGenerator.GetHexString(8, true)}-26";

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var marta = await AddPersonAsync("Marta", "Rosario", AccountKind.Teacher, password);
            var julio = await AddPersonAsync("Julio", "Peña", AccountKind.Teacher, password);
            var students = new List<ApplicationUser>();
            foreach (var (name, lastname) in new[]
                     {
                         ("Leo", "Castillo"), ("Valentina", "Cruz"), ("Diego", "Santana"), ("Camila", "Ortiz"),
                         ("Andrés", "Mejía"), ("Sofía", "Guzmán"), ("Mateo", "Rivas"), ("Isabela", "Luna"),
                         ("Samuel", "Tejada")
                     })
            {
                students.Add(await AddPersonAsync(name, lastname, AccountKind.Student, password));
            }

            var paula = await AddPersonAsync("Paula", "Medrano", AccountKind.Student, password);

            marta.Bio = "Profesora de Matemáticas y Ciencias. Contesto los mensajes en horario de clase.";
            marta.OfficeHoursEnabled = true;
            marta.OfficeDays = OfficeHours.WeekDays;
            marta.OfficeFrom = 8 * 60;
            marta.OfficeTo = 18 * 60;

            await AddMathAsync(marta, students, paula);
            await AddScienceAsync(marta, students);
            await AddHistoryAsync(julio, students);
            await AddOldClassAsync(marta, students);
            AddCommunity(marta, julio);
            AddChats(marta, julio, students);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            Console.WriteLine("Listo. Entra con cualquiera de estas cuentas:");
            Console.WriteLine($"  Docente:     marta{Mail}");
            Console.WriteLine($"  Estudiante:  leo{Mail}");
            Console.WriteLine($"  Contraseña:  {password}");
        }

        private async Task<ApplicationUser> AddPersonAsync(string name, string lastname, AccountKind kind, string password)
        {
            var letters = name.Normalize(NormalizationForm.FormD).Where(char.IsAsciiLetter).ToArray();
            var email = new string(letters).ToLowerInvariant() + Mail;
            var user = new ApplicationUser
            {
                Name = name,
                Lastname = lastname,
                Email = email,
                UserName = email,
                EmailConfirmed = true,
                Kind = kind,
                TimeZoneId = "America/Santo_Domingo",
                CreatedAt = _now.AddDays(-60)
            };

            var result = await _users.AddUserAsync(user, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(result.Errors.First().Description);
            }

            return user;
        }

        private async Task<Group> AddClassAsync(ApplicationUser owner, GroupForm form, IEnumerable<ApplicationUser> students)
        {
            var group = await _groups.CreateGroupAsync(form, owner.Id);
            group.CreationDate = _now.AddDays(-45);

            foreach (var student in students)
            {
                group.GroupMembers.Add(new GroupMember
                {
                    Name = "Estudiante",
                    UserId = student.Id,
                    ApplicationDate = _now.AddDays(-44),
                    State = true,
                    MemberType = MemberType.Publisher
                });
            }

            return group;
        }

        private async Task AddMathAsync(ApplicationUser marta, List<ApplicationUser> students, ApplicationUser paula)
        {
            var group = await AddClassAsync(marta, new GroupForm
            {
                Name = "Matemáticas",
                Section = "6.º A",
                Description = "Lunes, miércoles y viernes a las 8:00 a. m.\nTrae siempre regla, lápiz y calculadora.",
                Color = "azul",
                RequireApproval = true,
                StudentsCanPost = true
            }, students);

            group.GroupMembers.Add(new GroupMember
            {
                Name = "Estudiante",
                UserId = paula.Id,
                ApplicationDate = _now.AddHours(-3),
                Applied = true,
                MemberType = MemberType.Publisher
            });

            AddPost(group, marta, PostKind.Announcement, _now.AddDays(-12),
                "Bienvenidos a la clase",
                "Por aquí voy a publicar los avisos, el material y las tareas. Si tienes una duda, pregúntala en el muro: seguro alguien más la tiene.",
                students, 9, 4, pinned: true);

            var material = AddPost(group, marta, PostKind.Material, _now.AddDays(-3),
                "Pared de fracciones",
                "Úsala para comparar fracciones de un vistazo. También les dejo la guía con los cinco ejercicios de esta semana.",
                students, 8, 3);
            material.Attachments = await AddFilesAsync(marta, "pared-de-fracciones.png", "guia-de-fracciones.pdf");

            var question = AddPost(group, students[3], PostKind.Question, _now.AddHours(-22), null,
                "En el ejercicio 3, ¿hay que simplificar el resultado o se deja así?", students, 6, 0);
            question.PostComments = new List<PostComment>
            {
                NewComment(marta, "Siempre simplificado, Camila. Si no se puede simplificar más, lo dejas como está.", _now.AddHours(-21)),
                NewComment(students[0], "Yo tenía la misma duda, gracias.", _now.AddHours(-20))
            };

            AddPost(group, marta, PostKind.Announcement, _now.AddHours(-2),
                "Mañana, papel cuadriculado",
                "Vamos a dibujar fracciones, así que traigan papel cuadriculado y tres colores distintos.",
                students, 5, 2);

            AddAssignment(group, marta, "Tabla de equivalencias",
                "Completa la tabla del libro, página 38, con tres fracciones equivalentes en cada fila.",
                _now.AddDays(-14), _now.AddDays(-8), 10, students,
                new double?[] { 9, 10, 7.5, 8, 6, 10, 9.5, 8.5, 7 },
                "Muy bien. Revisa la fila de los sextos.");

            AddAssignment(group, marta, "La receta a la mitad",
                "Elige una receta de tu casa y calcula los ingredientes para la mitad de las personas. Explica cómo lo hiciste.",
                _now.AddDays(-9), _now.AddDays(-2), 20, students,
                new double?[] { 18, 19, 14, 16.5, 12, 20, null, 17, 15 },
                "Buena explicación. Escribe también las unidades de cada ingrediente.");

            var problems = AddAssignment(group, marta, "Problemas de fracciones, página 42",
                "Resuelve los cinco ejercicios en tu cuaderno y sube una foto donde se lea bien.",
                _now.AddDays(-3), Tomorrow(20), 20, students, new double?[9], null);
            problems.Submissions.Add(new Submission
            {
                StudentId = students[0].Id,
                Body = "Aquí está mi tarea. El 4 lo hice con un dibujo.",
                SubmittedAt = _now.AddHours(-5),
                Attachments = await AddFilesAsync(students[0], "cuaderno.jpg")
            });
            problems.Submissions.Add(new Submission
            {
                StudentId = students[5].Id,
                Body = "1) 15\n2) 3/5\n3) 3/8\n4) 1/4 de taza\n5) 10",
                SubmittedAt = _now.AddHours(-4)
            });

            var review = AddQuiz(group, marta, "Repaso de fracciones", "Cinco preguntas para llegar tranquilos al examen.", _now.AddDays(-4), true);
            AddQuestion(review, "¿Cuánto es 3/4 de 20?", "20 ÷ 4 = 5 y 5 × 3 = 15.", "15", "12", "16", "18");
            AddQuestion(review, "¿Qué fracción vale lo mismo que 1/2?", "Si multiplicas arriba y abajo por 4, sale 4/8.", "4/8", "2/3", "3/5", "1/4");
            AddQuestion(review, "¿Cuánto es 2/7 + 3/7?", "Con el mismo denominador se suman los numeradores.", "5/7", "5/14", "6/7", "1/7");
            AddQuestion(review, "¿Cuál es la mayor?", "Mientras más partes tiene el entero, más pequeña es cada una.", "1/2", "1/3", "1/4", "1/8");
            AddQuestion(review, "Una fracción propia es menor que 1.", "El numerador es más pequeño que el denominador.", "Verdadero", "Falso");
            AddAttempts(review, students, 0, 5, 3, 4, 2, 5, 4, 0, 3);

            var decimals = AddQuiz(group, marta, "Decimales a toda velocidad", "Para jugarlo en vivo, en clase.", _now.AddHours(-6), true);
            AddQuestion(decimals, "¿Cuál es el mayor?", "Compara primero los décimos.", "0.6", "0.5", "0.45", "0.399");
            AddQuestion(decimals, "¿Cómo se escribe 1/4 en decimal?", "1 ÷ 4 = 0.25.", "0.25", "0.4", "0.14", "4.1");
            AddQuestion(decimals, "¿Cuánto es 0.7 + 0.3?", "Siete décimos más tres décimos son diez décimos: un entero.", "1", "0.10", "1.1", "0.73");
            AddQuestion(decimals, "0.50 y 0.5 valen lo mismo.", "El cero del final no cambia el valor.", "Verdadero", "Falso");

            var draft = AddQuiz(group, marta, "Porcentajes, primera parte", null, _now.AddHours(-1), false);
            AddQuestion(draft, "¿Cuánto es el 10 % de 250?", "Para el 10 % se divide entre 10.", "25", "2.5", "50", "2500");
            AddQuestion(draft, "El 50 % es lo mismo que…", null, "1/2", "1/5", "5", "1/50");

            AddNotice(marta, paula, NotificationKind.JoinRequest, $"{paula.DisplayName} quiere entrar a {group.Name}",
                $"/clases/{group.Id}/personas", group, _now.AddHours(-3));

            await _context.SaveChangesAsync();

            AddNotice(marta, students[0], NotificationKind.Assignment, $"{students[0].DisplayName} entregó «{problems.Name}»",
                $"/tareas/{problems.Id}/entregas/{students[0].Id}", group, _now.AddHours(-5));
            AddNotice(marta, students[5], NotificationKind.Assignment, $"{students[5].DisplayName} entregó «{problems.Name}»",
                $"/tareas/{problems.Id}/entregas/{students[5].Id}", group, _now.AddHours(-4));

            foreach (var student in students)
            {
                AddNotice(student, marta, NotificationKind.Quiz, $"Nuevo quiz en {group.Name}: «{decimals.Name}»",
                    $"/quizzes/{decimals.Id}", group, _now.AddHours(-6));
            }
        }

        private async Task AddScienceAsync(ApplicationUser marta, List<ApplicationUser> students)
        {
            var group = await AddClassAsync(marta, new GroupForm
            {
                Name = "Ciencias Naturales",
                Section = "6.º A",
                Description = "Martes y jueves a las 10:00 a. m., en el laboratorio.",
                Color = "verde",
                StudentsCanPost = true
            }, students);

            AddPost(group, marta, PostKind.Announcement, _now.AddDays(-1),
                "El frijol ya germinó",
                "Midan su planta hoy y anoten la altura en el diario. El viernes comparamos los resultados.",
                students, 7, 5);

            AddAssignment(group, marta, "Diario de la semilla",
                "Durante diez días anota la altura de tu planta, cuánta agua le pusiste y qué cambió.",
                _now.AddDays(-10), Tomorrow(18).AddDays(3), 30, students, new double?[9], null);

            AddAssignment(group, marta, "Partes de la planta",
                "Dibuja una planta y señala raíz, tallo, hojas, flor y fruto.",
                _now.AddDays(-20), _now.AddDays(-13), 10, students,
                new double?[] { 10, 9, 8, 10, 7, 9.5, 8, 9, 10 }, "Dibujo muy claro.");

            var quiz = AddQuiz(group, marta, "¿Qué necesita una planta?", null, _now.AddDays(-7), true);
            AddQuestion(quiz, "¿Por dónde absorbe el agua la planta?", "La raíz toma el agua y las sales del suelo.", "Por la raíz", "Por la flor", "Por el fruto", "Por la semilla");
            AddQuestion(quiz, "¿Qué gas toma la planta para hacer la fotosíntesis?", null, "Dióxido de carbono", "Oxígeno", "Nitrógeno", "Hidrógeno");
            AddQuestion(quiz, "La fotosíntesis necesita luz.", null, "Verdadero", "Falso");
            AddAttempts(quiz, students, 3, 2, 3, 1, 3, 2, 3, 2, 3);
        }

        private async Task AddHistoryAsync(ApplicationUser julio, List<ApplicationUser> students)
        {
            var group = await AddClassAsync(julio, new GroupForm
            {
                Name = "Historia dominicana",
                Section = "6.º A",
                Description = "Lunes y jueves después del recreo.",
                Color = "naranja",
                StudentsCanPost = true
            }, students);

            AddPost(group, julio, PostKind.Announcement, _now.AddHours(-26),
                "Visita a la Zona Colonial",
                "Salimos el viernes a las 8:30. Necesito la autorización firmada antes del jueves.",
                students, 6, 6);

            AddAssignment(group, julio, "Línea de tiempo de la Independencia",
                "Ordena los hechos entre 1838 y 1844 y explica en una frase por qué importa cada uno.",
                _now.AddDays(-5), Tomorrow(18).AddDays(1), 25, students, new double?[9], null);

            AddAssignment(group, julio, "¿Quiénes fueron los trinitarios?",
                "Escribe media página con tus propias palabras.",
                _now.AddDays(-15), _now.AddDays(-9), 20, students,
                new double?[] { 17, 18, 15, 19, 13, 20, 16, 18, 14 }, "Bien explicado. Cita de dónde sacaste los datos.");
        }

        private async Task AddOldClassAsync(ApplicationUser marta, List<ApplicationUser> students)
        {
            var group = await AddClassAsync(marta, new GroupForm
            {
                Name = "Matemáticas",
                Section = "5.º A, año pasado",
                Color = "morado"
            }, students.Take(6));
            group.Archived = true;
        }

        private void AddCommunity(ApplicationUser marta, ApplicationUser julio)
        {
            _context.Posts.Add(new Post
            {
                OwnerId = julio.Id,
                Date = _now.AddDays(-2),
                Body = "¿Alguien ha probado hacer la línea de tiempo con cuerdas y tarjetas en el patio? A mis estudiantes les encantó y lo recordaron en el examen.",
                PostComments = new List<PostComment>
                {
                    NewComment(marta, "¡Qué buena idea! Lo voy a copiar para el ciclo del agua.", _now.AddDays(-1))
                }
            });
        }

        private void AddChats(ApplicationUser marta, ApplicationUser julio, List<ApplicationUser> students)
        {
            AddChat(marta, students[0], true,
                (students[0], "Profe, ¿puedo entregar el ejercicio 4 con un dibujo?", -30),
                (marta, "Claro que sí, Leo. Pero escribe también la operación.", -29.8),
                (students[0], "Perfecto, ya la subí. ¡Gracias!", -5));
            AddChat(marta, students[1], false,
                (students[1], "Buenas tardes, profe. Mañana llego tarde porque tengo cita con el dentista.", -1.5));
            AddChat(julio, students[0], true,
                (julio, "Leo, me falta tu autorización para la visita del viernes.", -25),
                (students[0], "Mi mamá la firma hoy y se la llevo mañana.", -24.5));
        }

        private void AddChat(ApplicationUser teacher, ApplicationUser student, bool read,
            params (ApplicationUser Sender, string Text, double Hours)[] messages)
        {
            var first = string.CompareOrdinal(teacher.Id, student.Id) < 0 ? teacher : student;
            _context.Conversations.Add(new Conversation
            {
                FirstUserId = first.Id,
                SecondUserId = first == teacher ? student.Id : teacher.Id,
                CreatedAt = _now.AddHours(messages[0].Hours),
                LastMessageAt = _now.AddHours(messages[^1].Hours),
                Messages = messages.Select(m => new ChatMessage
                {
                    SenderId = m.Sender.Id,
                    Body = m.Text,
                    SentAt = _now.AddHours(m.Hours),
                    ReadAt = read ? _now.AddHours(m.Hours + 0.1) : null
                }).ToList()
            });
        }

        private Post AddPost(Group group, ApplicationUser author, PostKind kind, DateTime date, string title, string body,
            List<ApplicationUser> students, int readers, int reactions, bool pinned = false)
        {
            var others = students.Where(s => s.Id != author.Id).ToList();
            var post = new Post
            {
                GroupId = group.Id,
                OwnerId = author.Id,
                Kind = kind,
                Date = date,
                Name = title,
                Body = body,
                Pinned = pinned,
                Reads = others.Take(readers).Select(s => new PostRead { UserId = s.Id, ReadAt = date.AddMinutes(40) }).ToList(),
                Reactions = others.Take(reactions).Select((s, i) => new Reaction
                {
                    OwnerId = s.Id,
                    Date = date.AddMinutes(45),
                    Type = i % 3 == 2 ? ReactionType.Love : ReactionType.Like
                }).ToList()
            };
            _context.Posts.Add(post);
            return post;
        }

        private static PostComment NewComment(ApplicationUser author, string body, DateTime date)
        {
            return new PostComment { OwnerId = author.Id, Body = body, Date = date };
        }

        private Assignment AddAssignment(Group group, ApplicationUser author, string title, string instructions,
            DateTime created, DateTime due, double maxScore, List<ApplicationUser> students, double?[] scores, string feedback)
        {
            var assignment = new Assignment
            {
                GroupId = group.Id,
                OwnerId = author.Id,
                Name = title,
                Instructions = instructions,
                CreatedAt = created,
                DueAt = due,
                AllowLate = true,
                MaxScore = maxScore,
                Submissions = students.Select((s, i) => (Student: s, Score: scores[i]))
                    .Where(x => x.Score.HasValue)
                    .Select(x => new Submission
                    {
                        StudentId = x.Student.Id,
                        Body = "Listo, aquí está mi trabajo.",
                        SubmittedAt = due.AddHours(-6),
                        Score = x.Score,
                        Feedback = feedback,
                        GradedAt = due.AddDays(1),
                        GradedById = author.Id
                    }).ToList()
            };
            _context.Assignments.Add(assignment);
            return assignment;
        }

        private Quiz AddQuiz(Group group, ApplicationUser author, string title, string description, DateTime created, bool published)
        {
            var quiz = new Quiz
            {
                GroupId = group.Id,
                OwnerId = author.Id,
                Name = title,
                Description = description,
                CreatedAt = created,
                Published = published,
                MaxAttempts = 2,
                ShuffleQuestions = false,
                SecondsPerQuestion = 20,
                Questions = new List<QuizQuestion>(),
                Attempts = new List<QuizAttempt>()
            };
            _context.Quizzes.Add(quiz);
            return quiz;
        }

        private static void AddQuestion(Quiz quiz, string text, string explanation, string correct, params string[] others)
        {
            var place = others.Length == 1 ? 0 : quiz.Questions.Count % (others.Length + 1);
            var options = others.ToList();
            options.Insert(place, correct);

            quiz.Questions.Add(new QuizQuestion
            {
                Text = text,
                Explanation = explanation,
                Order = quiz.Questions.Count,
                Options = options.Select((o, i) => new QuizOption { Text = o, IsCorrect = i == place, Order = i }).ToList()
            });
        }

        private void AddAttempts(Quiz quiz, List<ApplicationUser> students, params int[] results)
        {
            bool IsRight(int question, int student) => (question + student) % quiz.Questions.Count < results[student];

            for (var i = 0; i < results.Length; i++)
            {
                if (results[i] == 0)
                {
                    continue;
                }

                quiz.Attempts.Add(new QuizAttempt
                {
                    UserId = students[i].Id,
                    StartedAt = quiz.CreatedAt.AddHours(3 + i),
                    FinishedAt = quiz.CreatedAt.AddHours(3 + i).AddMinutes(4),
                    Correct = results[i],
                    Total = quiz.Questions.Count,
                    Answers = quiz.Questions.Select((q, index) => new QuizAnswer
                    {
                        Question = q,
                        Option = IsRight(index, i) ? q.Options.First(o => o.IsCorrect) : q.Options.First(o => !o.IsCorrect),
                        IsCorrect = IsRight(index, i)
                    }).ToList()
                });
            }
        }

        private void AddNotice(ApplicationUser recipient, ApplicationUser actor, NotificationKind kind, string message,
            string url, Group group, DateTime date)
        {
            _context.Notifications.Add(new Notification
            {
                RecipientId = recipient.Id,
                ActorId = actor.Id,
                Kind = kind,
                Message = message,
                Url = url,
                GroupId = group.Id,
                CreatedAt = date
            });
        }

        private async Task<List<Attachment>> AddFilesAsync(ApplicationUser owner, params string[] names)
        {
            var files = new List<IFormFile>();
            foreach (var name in names)
            {
                var stream = new MemoryStream(await File.ReadAllBytesAsync(Path.Combine(_folder, name)));
                files.Add(new FormFile(stream, 0, stream.Length, "archivos", name));
            }

            return await _files.SaveAsync(files, owner.Id);
        }

        private DateTime Tomorrow(int hour)
        {
            var zone = OfficeHours.FindZone(null);
            var local = TimeZoneInfo.ConvertTimeFromUtc(_now, zone).Date.AddDays(1).AddHours(hour);
            return TimeZoneInfo.ConvertTimeToUtc(local, zone);
        }
    }
}
