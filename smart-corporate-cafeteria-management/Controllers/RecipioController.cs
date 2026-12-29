using System.Text.Json;
using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Services;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Employee,Kitchen Staff,Procurement Staff")]
    public class RecipioController : Controller
    {
        private readonly CafeteriaDbContext _db;
        private readonly IRecipioService _recipio;
        private readonly IFoodDataCentralService _foodDataCentral;
        private readonly IRecipioCafeteriaContextService _cafeteriaContext;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<RecipioController> _logger;

        public RecipioController(
            CafeteriaDbContext db,
            IRecipioService recipio,
            IFoodDataCentralService foodDataCentral,
            IRecipioCafeteriaContextService cafeteriaContext,
            UserManager<ApplicationUser> userManager,
            ILogger<RecipioController> logger)
        {
            _db = db;
            _recipio = recipio;
            _foodDataCentral = foodDataCentral;
            _cafeteriaContext = cafeteriaContext;
            _userManager = userManager;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null) return Challenge();

            var conversations = await _db.RecipioConversations.AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.UpdatedAtUtc)
                .Take(50)
                .Select(c => new RecipioConversationSummaryViewModel
                {
                    Id = c.RecipioConversationId,
                    Title = c.Title,
                    UpdatedAtUtc = c.UpdatedAtUtc,
                    Preview = c.Messages.OrderByDescending(m => m.CreatedAtUtc)
                        .Select(m => m.Content).FirstOrDefault() ?? string.Empty
                })
                .ToListAsync(cancellationToken);

            return View(new RecipioIndexViewModel { Conversations = conversations });
        }

        [HttpGet]
        public async Task<IActionResult> History(int id, CancellationToken cancellationToken)
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null) return Unauthorized();

            var conversation = await _db.RecipioConversations.AsNoTracking()
                .Where(c => c.RecipioConversationId == id && c.UserId == userId)
                .Select(c => new
                {
                    c.RecipioConversationId,
                    c.Title,
                    Messages = c.Messages.OrderBy(m => m.CreatedAtUtc)
                        .Select(m => new
                        {
                            m.RecipioMessageId,
                            m.Role,
                            m.Content,
                            m.CreatedAtUtc,
                            m.UsedWebGrounding,
                            m.SourcesJson
                        }).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (conversation is null) return NotFound();

            var messages = conversation.Messages.Select(m => new RecipioHistoryMessageViewModel
            {
                Id = m.RecipioMessageId,
                Role = m.Role,
                Content = m.Content,
                CreatedAtUtc = m.CreatedAtUtc,
                UsedWebGrounding = m.UsedWebGrounding,
                Sources = DeserializeSources(m.SourcesJson)
            }).ToList();

            return Json(new RecipioHistoryViewModel
            {
                ConversationId = conversation.RecipioConversationId,
                Title = conversation.Title,
                Messages = messages
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(
            [FromBody] RecipioSendRequest request,
            CancellationToken cancellationToken)
        {
            using var sendTiming = new SendTimingScope(_logger, cancellationToken);
            if (!ModelState.IsValid)
            {
                sendTiming.Outcome = "validation_failure";
                return BadRequest(new { error = "Enter a question of 1 to 4,000 characters." });
            }

            var userId = _userManager.GetUserId(User);
            if (userId is null)
            {
                sendTiming.Outcome = "unauthorized";
                return Unauthorized(new { error = "Please sign in again." });
            }

            var message = request.Message.Trim();
            if (string.IsNullOrWhiteSpace(message))
            {
                sendTiming.Outcome = "validation_failure";
                return BadRequest(new { error = "Enter a question before sending." });
            }

            RecipioConversation? conversation = await MeasureSendStageAsync(
                "conversation_load_or_create",
                async () =>
                {
                    if (request.ConversationId is int conversationId)
                    {
                        return await _db.RecipioConversations
                            .SingleOrDefaultAsync(c =>
                                c.RecipioConversationId == conversationId && c.UserId == userId,
                                cancellationToken);
                    }

                    var newConversation = new RecipioConversation
                    {
                        UserId = userId,
                        Title = MakeTitle(message),
                        CreatedAtUtc = DateTime.UtcNow,
                        UpdatedAtUtc = DateTime.UtcNow
                    };
                    _db.RecipioConversations.Add(newConversation);
                    await _db.SaveChangesAsync(cancellationToken);
                    return newConversation;
                },
                cancellationToken);
            if (conversation is null)
            {
                sendTiming.Outcome = "conversation_not_found";
                return NotFound(new { error = "That conversation was not found." });
            }

            RecipioMessage userMessage = await MeasureSendStageAsync(
                "user_message_persistence",
                async () =>
                {
                    var savedMessage = new RecipioMessage
                    {
                        RecipioConversationId = conversation.RecipioConversationId,
                        Role = "user",
                        Content = message,
                        CreatedAtUtc = DateTime.UtcNow
                    };
                    _db.RecipioMessages.Add(savedMessage);
                    conversation.UpdatedAtUtc = DateTime.UtcNow;
                    await _db.SaveChangesAsync(cancellationToken);
                    return savedMessage;
                },
                cancellationToken);

            try
            {
                var priorMessages = await MeasureSendStageAsync(
                    "history_retrieval",
                    () => _db.RecipioMessages.AsNoTracking()
                        .Where(m => m.RecipioConversationId == conversation.RecipioConversationId &&
                                    m.RecipioMessageId != userMessage.RecipioMessageId)
                        .OrderByDescending(m => m.CreatedAtUtc)
                        .Take(8)
                        .OrderBy(m => m.CreatedAtUtc)
                        .Select(m => new RecipioHistoryMessageViewModel
                        {
                            Id = m.RecipioMessageId,
                            Role = m.Role,
                            Content = m.Content,
                            CreatedAtUtc = m.CreatedAtUtc
                        })
                        .ToListAsync(cancellationToken),
                    cancellationToken);

                var cafeteriaData = await MeasureSendStageAsync(
                    "cafeteria_context_build",
                    () => _cafeteriaContext.BuildContextAsync(User, message, cancellationToken),
                    cancellationToken);
                string? nutritionData = null;
                if (IsNutritionQuestion(message))
                {
                    nutritionData = await MeasureSendStageAsync(
                        "usda_nutrition_lookup",
                        () => _foodDataCentral.FindNutritionAsync(
                            ExtractNutritionFoodQuery(message), cancellationToken),
                        cancellationToken);
                }

                var answer = await _recipio.AskAsync(
                    message,
                    priorMessages,
                    cafeteriaData,
                    nutritionData,
                    cancellationToken);

                var sources = answer.Sources.ToList();
                if (!string.IsNullOrWhiteSpace(nutritionData) &&
                    !sources.Any(s => s.Url.Equals("https://fdc.nal.usda.gov/", StringComparison.OrdinalIgnoreCase)))
                {
                    sources.Add(new RecipioSourceViewModel
                    {
                        Title = "USDA FoodData Central",
                        Url = "https://fdc.nal.usda.gov/"
                    });
                }

                var assistantMessage = new RecipioMessage
                {
                    RecipioConversationId = conversation.RecipioConversationId,
                    Role = "assistant",
                    Content = answer.Text,
                    UsedWebGrounding = answer.UsedWebGrounding,
                    SourcesJson = JsonSerializer.Serialize(sources),
                    CreatedAtUtc = DateTime.UtcNow
                };
                await MeasureSendStageAsync(
                    "assistant_message_persistence",
                    async () =>
                    {
                        _db.RecipioMessages.Add(assistantMessage);
                        conversation.UpdatedAtUtc = assistantMessage.CreatedAtUtc;
                        await _db.SaveChangesAsync(cancellationToken);
                        return true;
                    },
                    cancellationToken);

                sendTiming.Outcome = "success";
                return Json(new RecipioSendResponse
                {
                    ConversationId = conversation.RecipioConversationId,
                    Title = conversation.Title,
                    MessageId = assistantMessage.RecipioMessageId,
                    Answer = answer.Text,
                    UsedWebGrounding = answer.UsedWebGrounding,
                    Sources = sources
                });
            }
            catch (RecipioConfigurationException ex)
            {
                sendTiming.Outcome = "configuration_failure";
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = ex.Message });
            }
            catch (RecipioProviderException ex)
            {
                sendTiming.Outcome = "provider_failure";
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = ex.Message });
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                sendTiming.Outcome = "request_cancelled";
                // The request is already aborted; do not attempt to write an HTTP response.
                throw;
            }
        }

        private async Task<T> MeasureSendStageAsync<T>(
            string stage,
            Func<Task<T>> operation,
            CancellationToken cancellationToken)
        {
            var timer = Stopwatch.StartNew();
            var outcome = "success";
            try
            {
                return await operation();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                outcome = "request_cancelled";
                throw;
            }
            catch (OperationCanceledException)
            {
                outcome = "cancelled";
                throw;
            }
            catch
            {
                outcome = "failure";
                throw;
            }
            finally
            {
                timer.Stop();
                _logger.LogInformation(
                    "Recipio Send stage completed. Stage={Stage}; Outcome={Outcome}; Attempt={Attempt}; ElapsedMilliseconds={ElapsedMilliseconds}.",
                    stage,
                    outcome,
                    1,
                    (long)timer.Elapsed.TotalMilliseconds);
            }
        }

        private sealed class SendTimingScope : IDisposable
        {
            private readonly ILogger<RecipioController> _logger;
            private readonly CancellationToken _requestCancellationToken;
            private readonly Stopwatch _timer = Stopwatch.StartNew();

            public SendTimingScope(
                ILogger<RecipioController> logger,
                CancellationToken requestCancellationToken)
            {
                _logger = logger;
                _requestCancellationToken = requestCancellationToken;
            }

            public string Outcome { get; set; } = "unhandled_failure";

            public void Dispose()
            {
                _timer.Stop();
                if (_requestCancellationToken.IsCancellationRequested && Outcome == "unhandled_failure")
                    Outcome = "request_cancelled";
                _logger.LogInformation(
                    "Recipio Send request completed. Stage={Stage}; Outcome={Outcome}; ElapsedMilliseconds={ElapsedMilliseconds}.",
                    "send_total",
                    Outcome,
                    (long)_timer.Elapsed.TotalMilliseconds);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null) return Unauthorized();

            var conversation = await _db.RecipioConversations
                .SingleOrDefaultAsync(c => c.RecipioConversationId == id && c.UserId == userId, cancellationToken);
            if (conversation is null) return NotFound();

            _db.RecipioConversations.Remove(conversation);
            await _db.SaveChangesAsync(cancellationToken);
            return NoContent();
        }

        private static string MakeTitle(string message)
        {
            var title = message.Replace('\r', ' ').Replace('\n', ' ').Trim();
            return title.Length <= 72 ? title : title[..69].TrimEnd() + "…";
        }

        private static bool IsNutritionQuestion(string message)
        {
            var value = message.ToLowerInvariant();
            if (new[] { "recommendation", "guideline", "health benefit", "weekly menu", "recipe" }.Any(value.Contains))
                return false;
            return new[] { "nutrition facts", "nutrition information", "nutrition in", "calorie", "calories in", "protein in", "carbohydrate", "carbs in", "fat in", "fiber in", "fibre in", "sodium in", "sugar in", "per 100g", "per serving" }
                .Any(value.Contains);
        }

        private static string ExtractNutritionFoodQuery(string message)
        {
            var value = message.Trim().TrimEnd('?', '.', '!');
            foreach (var marker in new[] { " calories in ", " nutrition in ", " macros in ", " nutrients in ", " calories of ", " nutrition for ", " nutrients for ", " macros for ", " in " })
            {
                var markerIndex = value.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
                if (markerIndex >= 0 && markerIndex + marker.Length < value.Length)
                {
                    value = value[(markerIndex + marker.Length)..].Trim();
                    break;
                }
            }
            value = System.Text.RegularExpressions.Regex.Replace(value, @"\b\d+(?:\.\d+)?\s*(?:g|grams?|oz|ounces?|ml|cups?)\b", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            value = System.Text.RegularExpressions.Regex.Replace(value, @"^(?:how many |what is |what are |the )", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return value.Trim();
        }

        private static IReadOnlyList<RecipioSourceViewModel> DeserializeSources(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return Array.Empty<RecipioSourceViewModel>();
            try
            {
                return JsonSerializer.Deserialize<List<RecipioSourceViewModel>>(json) ?? new List<RecipioSourceViewModel>();
            }
            catch (JsonException)
            {
                return Array.Empty<RecipioSourceViewModel>();
            }
        }
    }
}
