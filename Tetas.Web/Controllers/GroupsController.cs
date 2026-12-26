namespace Tetas.Web.Controllers
{
    using Common.ViewModels;
    using Domain.Helpers;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.Mvc.Rendering;
    using Microsoft.AspNetCore.RateLimiting;
    using Microsoft.Extensions.Options;
    using QRCoder;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using Tetas.Repositories.Contracts;
    using Tetas.Repositories.Implementations;
    using Tetas.Web.Config;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class GroupsController : PsBaseController
    {
        private readonly ClassService _classes;
        private readonly PostService _posts;
        private readonly AssignmentService _assignments;
        private readonly QuizService _quizzes;
        private readonly IGroup _groups;
        private readonly IPsSelectList _selectList;
        private readonly INotification _notifications;
        private readonly BrandOptions _brand;

        public GroupsController(IUserHelper userHelper, ClassService classes, PostService posts, AssignmentService assignments,
            QuizService quizzes, IGroup groups, IPsSelectList selectList, INotification notifications,
            IOptions<BrandOptions> brand) : base(userHelper)
        {
            _classes = classes;
            _posts = posts;
            _assignments = assignments;
            _quizzes = quizzes;
            _groups = groups;
            _selectList = selectList;
            _notifications = notifications;
            _brand = brand.Value;
        }

        [HttpGet("/clases")]
        public async Task<IActionResult> Index()
        {
            ViewData["Kind"] = (await CurrentUser()).Kind;
            ViewData["Community"] = _posts.CommunityEnabled;
            return View(await _groups.GetMyGroupsAsync(UserId));
        }

        [HttpGet("/clases/nueva")]
        public async Task<IActionResult> Create()
        {
            await LoadTypesAsync();
            var used = (await _groups.GetMyGroupsAsync(UserId)).Select(g => g.Color).ToList();
            var start = ClassColors.All.ToList().IndexOf(ClassColors.Default);
            var free = ClassColors.All.Skip(start).Concat(ClassColors.All.Take(start)).FirstOrDefault(c => !used.Contains(c));
            return View(new GroupForm { Color = free ?? ClassColors.Default });
        }

        [HttpPost("/clases/nueva")]
        public async Task<IActionResult> Create(GroupForm form)
        {
            if (!ModelState.IsValid)
            {
                await LoadTypesAsync();
                return View(form);
            }

            var group = (await _classes.CreateAsync(form, UserId)).Value;
            return Redirect($"/clases/{group.Id}/invitar");
        }

        private async Task LoadTypesAsync()
        {
            ViewData["Types"] = await _selectList.GetListGroupTypes();
        }

        private async Task<GroupDetailModel> LoadAsync(long id, string tab)
        {
            var result = await _classes.GetDetailAsync(id, UserId);
            if (result.Succeeded)
            {
                ViewData["Tab"] = tab;
                ViewData["Class"] = result.Value;
            }

            return result.Value;
        }

        [HttpGet("/clases/{id:long}")]
        public async Task<IActionResult> Wall(long id)
        {
            var detail = await LoadAsync(id, "muro");
            if (detail == null)
            {
                return NotFound();
            }

            var assignments = (await _assignments.GetForGroupAsync(id, UserId)).Value;
            var page = new WallPage
            {
                Class = detail,
                Posts = (await _posts.GetWallAsync(id, UserId, null)).Value,
                Upcoming = assignments
                    .Where(a => detail.IsStaff
                        ? a.ToGradeCount > 0 || a.DueAt == null || a.DueAt > System.DateTime.UtcNow
                        : a.Status == WorkStatus.Pending || a.Status == WorkStatus.Missing || a.Status == WorkStatus.Returned)
                    .OrderBy(a => a.DueAt ?? System.DateTime.MaxValue).Take(4).ToList(),
                Live = (await _quizzes.GetForGroupAsync(id, UserId)).Value.FirstOrDefault(q => q.IsLive)
            };
            await _notifications.MarkTargetReadAsync(UserId, $"/clases/{id}");
            return View(page);
        }

        [HttpGet("/clases/{id:long}/publicaciones")]
        public async Task<IActionResult> MorePosts(long id, long antes)
        {
            var result = await _posts.GetWallAsync(id, UserId, antes);
            return result.Succeeded ? PartialView("_PostList", result.Value) : Problem(result);
        }

        [HttpGet("/clases/{id:long}/tareas")]
        public async Task<IActionResult> Assignments(long id)
        {
            if (await LoadAsync(id, "tareas") == null)
            {
                return NotFound();
            }

            return View((await _assignments.GetForGroupAsync(id, UserId)).Value);
        }

        [HttpGet("/clases/{id:long}/quizzes")]
        public async Task<IActionResult> Quizzes(long id)
        {
            if (await LoadAsync(id, "quizzes") == null)
            {
                return NotFound();
            }

            return View((await _quizzes.GetForGroupAsync(id, UserId)).Value);
        }

        [HttpGet("/clases/{id:long}/personas")]
        public async Task<IActionResult> Members(long id)
        {
            if (await LoadAsync(id, "personas") == null)
            {
                return NotFound();
            }

            await _notifications.MarkTargetReadAsync(UserId, $"/clases/{id}/personas");
            return View((await _classes.GetMembersAsync(id, UserId)).Value);
        }

        [HttpGet("/clases/{id:long}/notas")]
        public async Task<IActionResult> Grades(long id)
        {
            if (await LoadAsync(id, "notas") == null)
            {
                return NotFound();
            }

            return View((await _classes.GetGradebookAsync(id, UserId)).Value);
        }

        [HttpGet("/clases/{id:long}/notas.csv")]
        public async Task<IActionResult> GradesFile(long id)
        {
            var detail = (await _classes.GetDetailAsync(id, UserId)).Value;
            if (detail == null || !detail.IsStaff)
            {
                return NotFound();
            }

            var book = (await _classes.GetGradebookAsync(id, UserId)).Value;
            var csv = new StringBuilder();
            csv.AppendLine(string.Join(",", new[] { "Estudiante" }
                .Concat(book.Assignments.Select(a => $"{a.Title} ({TextHelper.Score(a.MaxScore)})"))
                .Append("Promedio %").Select(Cell)));

            foreach (var row in book.Rows)
            {
                csv.AppendLine(string.Join(",", new[] { row.Student.Name }
                    .Concat(book.Assignments.Select(a => Number(row.Cells[a.Id].Score)))
                    .Append(Number(row.Average)).Select(Cell)));
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"notas-{Slug(detail.Name)}.csv");
        }

        private static string Number(double? value)
        {
            return value?.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) ?? "";
        }

        private static string Cell(string value)
        {
            var text = value ?? "";
            if (text.Length > 0 && "=+-@\t\r".Contains(text[0]))
            {
                text = "'" + text;
            }

            return $"\"{text.Replace("\"", "\"\"")}\"";
        }

        private static string Slug(string text)
        {
            var slug = new string(text.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
            return slug.Length == 0 ? "clase" : slug;
        }

        [HttpGet("/clases/{id:long}/ajustes")]
        public async Task<IActionResult> Settings(long id)
        {
            var detail = await LoadAsync(id, "ajustes");
            if (detail == null)
            {
                return NotFound();
            }

            if (!detail.IsStaff)
            {
                return Problem(Result.Forbidden());
            }

            await LoadTypesAsync();
            var access = await _classes.GetAccessAsync(id, UserId);
            return View(new GroupForm
            {
                Name = detail.Name,
                Section = detail.Section,
                Description = detail.Description,
                Color = detail.Color,
                TypeId = access.Group.Type?.Id ?? 0,
                RequireApproval = detail.RequireApproval,
                CodeEnabled = detail.CodeEnabled,
                StudentsCanPost = detail.StudentsCanPost,
                StudentsCanMessage = detail.StudentsCanMessage
            });
        }

        [HttpPost("/clases/{id:long}/ajustes")]
        public async Task<IActionResult> Settings(long id, GroupForm form)
        {
            if (!ModelState.IsValid)
            {
                if (await LoadAsync(id, "ajustes") == null)
                {
                    return NotFound();
                }

                await LoadTypesAsync();
                return View(form);
            }

            var result = await _classes.UpdateAsync(id, form, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast("Guardamos los cambios de la clase.");
            return Redirect($"/clases/{id}/ajustes");
        }

        [HttpPost("/clases/{id:long}/silenciar")]
        public async Task<IActionResult> Mute(long id, bool silenciada, string volver)
        {
            var result = await _classes.SetMutedAsync(id, silenciada, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast(silenciada
                ? "Silenciaste la clase. Solo te avisaremos de lo importante: avisos del docente, tareas, notas y quizzes."
                : "Volverás a recibir todos los avisos de la clase.");
            return Redirect(Url.IsLocalUrl(volver) ? volver : $"/clases/{id}");
        }

        [HttpPost("/clases/{id:long}/archivar")]
        public async Task<IActionResult> Archive(long id, bool archivada)
        {
            var result = await _classes.SetArchivedAsync(id, archivada, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast(archivada
                ? "Archivaste la clase. Todos pueden leerla, pero nadie puede escribir."
                : "La clase está activa otra vez.");
            return Redirect($"/clases/{id}/ajustes");
        }

        [HttpPost("/clases/{id:long}/codigo")]
        public async Task<IActionResult> RegenerateCode(long id)
        {
            var result = await _classes.RegenerateCodeAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast("Este es tu código nuevo. El anterior ya no funciona.");
            return Redirect($"/clases/{id}/invitar");
        }

        [HttpGet("/clases/{id:long}/invitar")]
        public async Task<IActionResult> Invite(long id)
        {
            var detail = await LoadAsync(id, "invitar");
            if (detail == null || !detail.IsStaff)
            {
                return NotFound();
            }

            ViewData["Link"] = InviteLink(detail.Code);
            return View(detail);
        }

        [HttpGet("/clases/{id:long}/qr.svg")]
        public async Task<IActionResult> QrCode(long id)
        {
            var detail = (await _classes.GetDetailAsync(id, UserId)).Value;
            if (detail == null || !detail.IsStaff)
            {
                return NotFound();
            }

            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(InviteLink(detail.Code), QRCodeGenerator.ECCLevel.M);
            var svg = new SvgQRCode(data).GetGraphic(8, "#16241d", "#fffdf6", true, SvgQRCode.SizingMode.ViewBoxAttribute);
            return Content(svg, "image/svg+xml", Encoding.UTF8);
        }

        private string InviteLink(string code)
        {
            return _brand.Link(Request, $"/unirse/{code}");
        }

        [HttpPost("/clases/{id:long}/salir")]
        public async Task<IActionResult> Leave(long id)
        {
            var wasMember = (await _classes.GetAccessAsync(id, UserId)).IsMember;
            var result = await _classes.LeaveAsync(id, UserId);
            if (!result.Succeeded)
            {
                Toast(result.Message);
                return Redirect($"/clases/{id}");
            }

            Toast(wasMember ? "Saliste de la clase." : "Cancelaste tu solicitud.");
            return Redirect(wasMember ? "/clases" : "/");
        }

        [HttpPost("/clases/{id:long}/personas/{memberId:long}/{accion}")]
        public async Task<IActionResult> ChangeMember(long id, long memberId, string accion, MemberType rol)
        {
            var (result, message) = accion switch
            {
                "aprobar" => (await _classes.ApproveAsync(id, memberId, UserId), "Ya está en la clase."),
                "quitar" => (await _classes.RemoveAsync(id, memberId, UserId), "Ya no está en la clase."),
                "bloquear" => (await _classes.SetBanAsync(id, memberId, true, UserId), "No podrá volver a entrar."),
                "desbloquear" => (await _classes.SetBanAsync(id, memberId, false, UserId), "Puede volver a la clase."),
                "rol" => (await _classes.SetRoleAsync(id, memberId, rol, UserId), "Cambiamos su rol."),
                _ => (Result.NotFound(), null)
            };

            if (!result.Succeeded && result.Status != ResultStatus.Forbidden)
            {
                return Problem(result);
            }

            Toast(result.Succeeded ? message : result.Message);
            return Redirect($"/clases/{id}/personas");
        }

        [AllowAnonymous]
        [HttpGet("/unirse")]
        [EnableRateLimiting(RequestLimits.Codes)]
        public async Task<IActionResult> JoinByCode(string codigo)
        {
            var code = GroupRepository.NormalizeCode(codigo);
            if (code.Length == 0)
            {
                return View("Join", null);
            }

            if (await _groups.GetPreviewAsync(code, UserId) == null)
            {
                ViewData["Code"] = code;
                ViewData["Error"] = ClassService.Describe(new JoinResult { Status = JoinStatus.NotFound });
                return View("Join", null);
            }

            return Redirect($"/unirse/{code}");
        }

        [AllowAnonymous]
        [HttpGet("/unirse/{codigo}")]
        [EnableRateLimiting(RequestLimits.Codes)]
        public async Task<IActionResult> Join(string codigo)
        {
            var preview = await _groups.GetPreviewAsync(codigo, UserId);
            if (preview == null)
            {
                ViewData["Code"] = GroupRepository.NormalizeCode(codigo);
                ViewData["Error"] = ClassService.Describe(new JoinResult { Status = JoinStatus.NotFound });
            }
            else if (preview.IsMember)
            {
                return Redirect($"/clases/{preview.Id}");
            }
            else if (!User.Identity.IsAuthenticated)
            {
                preview.Owner.PictureUrl = null;
            }

            return View(preview);
        }

        [HttpPost("/unirse/{codigo}")]
        [EnableRateLimiting(RequestLimits.Codes)]
        public async Task<IActionResult> ConfirmJoin(string codigo)
        {
            var result = await _classes.JoinAsync(codigo, await CurrentUser());
            if (result.Status != JoinStatus.Pending)
            {
                Toast(ClassService.Describe(result));
            }

            return result.Status switch
            {
                JoinStatus.Joined or JoinStatus.AlreadyMember => Redirect($"/clases/{result.GroupId}"),
                JoinStatus.NotFound => Redirect("/unirse"),
                _ => Redirect("/")
            };
        }
    }
}
