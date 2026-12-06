# ذاكرة جلسة: الجزء 3 (API Gateway بـ YARP) + شرح الجزء 2

التاريخ: 2026-12-06
المشروع: `D:\FMS_Project\Bakend\FMS` (الباك إند) و `D:\FMS_Project\Frontend\floor-page-refactored` (React)
الفرع الحالي: `feature/gateway` (منفرع من `feature/messaging`)

---

## 1. الروابط والمنافذ (للتجربة)

| الخدمة | العنوان | ملاحظة |
|---|---|---|
| **RabbitMQ Management (المتصفح)** | **http://localhost:15672** | المستخدم: `fms_user` / كلمة السر: `change_me_locally` (من `docker-compose.yml`) |
| RabbitMQ (AMQP) | `localhost:5672` | الـ API والـ Notifications بيتصلوا فيه |
| Gateway | http://localhost:5200 | الباب الوحيد للواجهة |
| FMS API | http://localhost:5290 | ما لازم الواجهة تحكيه مباشرة |
| FMS.Notifications | http://localhost:5295 | `/health` فقط |
| React (Vite) | http://localhost:5173 | `npm run dev` |

صفحة RabbitMQ بتشتغل بس لما الحاوية شغّالة (`docker compose up -d`)، ولازم Docker Desktop يكون شغّال.
من الصفحة: تبويب **Queues** بيعرض الـ queue والرسائل الموجودة فيها، وفيه dead letter queue للرسائل الفاشلة.

## 2. ترتيب التشغيل

1. RabbitMQ: `cd D:\FMS_Project\Bakend\FMS` ثم `docker compose up -d`
2. API: `cd FMS\FMS` ثم `dotnet run --launch-profile http`
3. Notifications: `cd FMS.Notifications` ثم `dotnet run --launch-profile FMS.Notifications`
4. Gateway: `cd FMS.Gateway` ثم `dotnet run --launch-profile http`
5. الواجهة: `cd D:\FMS_Project\Frontend\floor-page-refactored` ثم `npm run dev`

لازم RabbitMQ أولاً (الـ Notifications بتقع بدونه). بعدها الـ API والـ Notifications، وبعدين الـ Gateway.

## 3. المعمارية

```
المتصفح (React) -> Gateway :5200 -> API :5290 -> SQL Server
                        |                |
                        | /health        v
                        v            RabbitMQ -> Notifications :5295 -> إيميل
                   Notifications
```

### رحلة "نسيت كلمة السر"
1. React: `POST /api/auth/forgot-password`
2. Gateway: يولّد/يمرّر Correlation ID ويطبّق rate limit
3. API (`AuthService`): يحفظ التوكن + صف بجدول `EmailOutbox` بحالة `Pending`
4. `EmailOutboxWorker`: يقرأ الصفوف المعلّقة ويستدعي `EmailOutboxDispatchService`
5. `RabbitMqMessagePublisher`: ينشر الرسالة (مع publisher confirms)
6. `NotificationConsumerService`: يتأكد إن الرسالة مش مكررة، يركّب الإيميل ويبعته
7. بعد نجاح الإرسال فقط: ACK لـ RabbitMQ

### ماذا لو تعطل جزء؟
- Notifications طفت: الرسايل بتضل بالـ queue وبتنبعت لما ترجع.
- RabbitMQ وقع: الصفوف بتضل `Pending` بالقاعدة، والـ worker بيعيد (backoff 1، 2، 4... دقيقة، بعد 5 محاولات `Failed`).
- رسالة مكررة: جدول processed messages (`SqlProcessedMessageStore`) بيمنع إيميلين.
- رسالة سيئة أو فشلت 3 مرات: تروح لـ dead letter queue.
- Gateway وقع: الواجهة ما بتوصل لشي (نقطة فشل وحيدة، ولهذا مفيد نذكرها بالعرض).

## 4. المهمة 2 (RabbitMQ + Notifications): ملخص الكلاسات

| الكلاس | المشروع | وظيفته |
|---|---|---|
| `EmailOutboxWorker` | FMS | حلقة بالخلفية تعالج الـ outbox |
| `EmailOutboxDispatchService` | FMS.BusinessLogic | يحوّل صف الـ outbox لرسالة وينشرها، مع retry/backoff |
| `RabbitMqMessagePublisher` | FMS.BusinessLogic | ينشر لـ RabbitMQ ويستنى التأكيد |
| `PasswordResetRequested`, `EmailVerificationRequested`, `PasswordChanged`, `RabbitMqTopology` | FMS.Common | عقود الرسائل وأسماء الـ queue |
| `NotificationConsumerService` | FMS.Notifications | يسحب الرسايل ويرسل الإيميل ثم ACK |
| `SqlProcessedMessageStore` | FMS.Notifications | منع التكرار (idempotency) |
| `NotificationEmailComposer`, `LoggingEmailSender`, `SmtpEmailSender` | FMS.Notifications | تركيب وإرسال الإيميل (`Email:UseSmtp` يحدد أيهما) |

## 5. المهمة 3 (Gateway): التعديلات

### مشروع جديد `FMS.Gateway`
- `Program.cs`: YARP + Correlation ID middleware + Rate Limiter (policy `auth`: 10 طلبات/دقيقة لكل IP) + CORS.
- `appsettings.json`: كل التوجيه:
  - `/api/auth/*` → API (مع rate limit)
  - `/api/*` → API
  - `/hubs/*` → API (WebSockets بيمرّها YARP تلقائياً)
  - `/notifications/health` → Notifications `/health` (مع حذف prefix `/notifications`)
- `Properties/launchSettings.json`: منفذ 5200 / 7200.
- مضاف لـ `FMS/FMS.slnx`، والحزمة `Yarp.ReverseProxy 2.3.0`.

### تعديلات على مشاريع موجودة
- `FMS.Notifications`: الـ SDK من `Worker` إلى `Web`، `Program.cs` صار `WebApplication` وفيه `MapGet("/health")`، منفذ 5295.
- `FMS/Program.cs` و `FMS/appsettings.json`: شلنا CORS (انتقل للـ Gateway). الـ rate limit policies `auth` و `scan` بقيت.
- الواجهة: `.env` (محلي، غير محفوظ بـ git) = `VITE_API_URL=http://localhost:5200/api`، و `.env.example` اتحدّث لـ `https://localhost:7200/api`.
- `NOTES.md`: قسم Gateway فيه الفرق بين rate limit بالـ Gateway وبالـ API، ومشكلة الوصول المباشر للـ API.

الواجهة ما اتغيّر فيها كود؛ كل الطلبات بتمر من `src/api/client.js` وبتقرأ `VITE_API_URL`.

## 6. نتائج التجربة (اتجرّبت فعلياً بالـ curl)

- `/notifications/health` عبر الـ Gateway: 200 `{"status":"healthy"}`
- `X-Correlation-ID`: بيتولّد لو مش موجود، وبيرجع نفس القيمة لو انبعت
- CORS preflight من `http://localhost:5173`: 204 مع الـ headers الصحيحة
- 12 طلب login متتالي: الأوائل 400 (بيانات خاطئة) ثم **429** بعد تجاوز الـ 10
- **ما اتجرّب:** صفحات React بالمتصفح (لازم المستخدم يجرّبها)، وسيناريو إيقاف/تشغيل Notifications مع إيميلات فعلية

## 7. مشاكل لقيناها بالطريق (مهمة)

1. **الفرع `feature/messaging` المحفوظ (committed) ما كان يبني.** كود محفوظ بيستخدم ملفات/خصائص ما اتعمل لها commit:
   - `AdminResetPasswordDto` (مستخدم بـ `UserService` من commit `b96ddf4`، والملف ما اتعمله commit)
   - الخاصية `UserNotification.DispatchAt` (مستخدمة بـ `FmsContext.cs`)
   - الحل: الشغل العالق رجع للـ working directory ويبني الآن بدون أخطاء.
2. **`git stash`:** عملت stash للشغل العالق بالبداية، وبعدين رجعته. النسخة الأصلية لسا موجودة بـ `stash@{0}` كاحتياط (ممكن تنحذف بـ `git stash drop` لما تتأكد).
3. **مجلدات `bin/` و `obj/` متتبَّعة بـ git** (ما في `.gitignore` بالمستودع، والـ `.gitignore` اللي في الشغل العالق untracked). كل build بيغيّر عشرات الملفات. لازم نتجنب `git add -A`.
4. تحذيرات أمان NuGet (Azure.Identity، Microsoft.Data.SqlClient 5.1.1...) موجودة من قبل، مش من شغلنا.

## 8. حالة Git (وقت كتابة الملف)

- ما في أي commit ولا push من شغل الـ Gateway.
- الملفات الجديدة/المعدّلة بالـ working directory:
  - جديد: `FMS.Gateway/` (بدون bin/obj)، `GATEWAY_SESSION_MEMORY.md` (هذا الملف)
  - معدّل: `FMS.Notifications/*`، `FMS/Program.cs`، `FMS/appsettings.json`، `FMS/FMS.slnx`، `NOTES.md`
- الشغل العالق القديم (email verification، viewer، scan، password policy...) لسا غير ملتزم، ومخلوط بنفس الـ working directory.
- المستخدم قال إنه ما بقدر يرفع هسا، وهو بجرّب بنفسه، وبعدها بيرجع ويحكي عن GitHub.

## 9. المتبقي

- [ ] المستخدم يجرّب الواجهة ويتأكد إنها شغّالة من خلف الـ Gateway
- [ ] ترتيب الـ commits: المهمة بتطلب commits صغيرة متتالية. الاقتراح: commit منفصل للشغل القديم أولاً، وبعدين commits صغيرة للـ Gateway فقط، بدون `bin/obj`
- [ ] PR مستقل للجزأين 2 و 3 (ورفع الشغل نهاية كل يوم)
- [ ] الجزء 4 (العرض 15 دقيقة): رسمة قبل/بعد، رحلة رسالة "نسيت كلمة السر" مع ماذا لو، عرض حي (إيقاف Notifications وتشغيلها)، الرأي الشخصي
- [ ] اختياري: حل مشكلة الوصول المباشر للـ API (شبكة مغلقة، أو secret header من الـ Gateway، أو mTLS). مشروحة بـ `NOTES.md` وغير منفذة.

## 10. تفضيلات المستخدم (للتذكير)

- ما ننفذ إلا لما يكتب "نفذ".
- يبي يفهم كل خطوة ويقرر معنا؛ الشرح بالعربي وبشكل بسيط وقصير، ويفضّل رسومات.
- ما يبي commits كثيرة صغيرة عادةً، بس مهمة الـ Gateway نفسها بتطلب commits صغيرة متتالية (لسا ما حسمها).
