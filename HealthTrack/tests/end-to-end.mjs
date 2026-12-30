// End-to-end checks for HealthTrack. Start the website first, then run:  node tests/end-to-end.mjs
// One run signs in more than 20 times, and the site allows 20 attempts a minute. Start it with a higher limit:
//   dotnet run --launch-profile http -- --Security:SignInAttemptsPerMinute=200
// It uses the demo accounts from DemoDataSeeder.cs and creates its own test users, so it can be run again.
const base = process.env.HEALTHTRACK_URL ?? 'http://localhost:5180';
const demoPassword = 'HealthTrack#2026';
const run = Date.now();
const results = [];

/** A small browser: keeps cookies, follows redirects and sends the antiforgery token. */
class Browser {
  cookies = new Map();
  async request(path, options = {}, hops = 0) {
    const response = await fetch(new URL(path, base), {
      ...options, redirect: 'manual',
      headers: { ...options.headers, cookie: [...this.cookies].map(([k, v]) => `${k}=${v}`).join('; ') }
    });
    for (const line of response.headers.getSetCookie()) {
      const [pair] = line.split(';');
      const at = pair.indexOf('=');
      if (pair.slice(at + 1)) this.cookies.set(pair.slice(0, at), pair.slice(at + 1)); else this.cookies.delete(pair.slice(0, at));
    }
    if (response.status >= 300 && response.status < 400 && hops < 5)
      return this.request(response.headers.get('location'), {}, hops + 1);
    return { status: response.status, headers: response.headers, url: response.url, html: await response.text() };
  }
  get(path) { return this.request(path); }
  async post(path, fields, formPage = path) {
    const page = await this.get(formPage);
    const token = page.html.match(/__RequestVerificationToken" type="hidden" value="([^"]+)"/)?.[1];
    const body = new URLSearchParams(Array.isArray(fields) ? fields : Object.entries(fields));
    if (token) body.append('__RequestVerificationToken', token);
    return this.request(path, { method: 'POST', body, headers: { 'content-type': 'application/x-www-form-urlencoded' } });
  }
  login(email, password = demoPassword) { return this.post('/Account/Login', { Email: email, Password: password }); }
}

async function check(id, name, test) {
  try {
    const detail = await test();
    results.push([id, name, detail === true || detail === undefined, detail === true || detail === undefined ? '' : String(detail)]);
  } catch (error) { results.push([id, name, false, error.message]); }
}
const has = (page, text) => page.html.includes(text) || `expected "${text}" at ${page.url} (${page.status})`;
const lacks = (page, text) => !page.html.includes(text) || `did not expect "${text}"`;
const day = offset => { const d = new Date(); d.setDate(d.getDate() + offset); return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`; };

const soon = new Date(Date.now() + 10 * 60000).toTimeString().slice(0, 5);

const visitor = new Browser(), amaya = new Browser(), dinesh = new Browser(), ruwan = new Browser(), elena = new Browser(), admin = new Browser(), newClient = new Browser();
const newEmail = `test${run}@example.test`;
const registration = { Role: 'Client', FullName: `Test Person ${run}`, Email: newEmail, Password: 'Str0ng!pass', ConfirmPassword: 'Str0ng!pass', DateOfBirth: '1995-05-05', Gender: 'Female', HeightCm: '170', WeightKg: '65.5', Goal: 'StayHealthy', AcceptPrivacy: 'true' };

// Registration and sign-in
await check('T01', 'A page that needs sign-in sends a visitor to the sign-in page', async () => has(await visitor.get('/Client/Dashboard'), 'Keep me signed in'));
await check('T02', 'Registration refuses a weak password', async () => has(await visitor.post('/Account/Register', { ...registration, Password: 'password', ConfirmPassword: 'password' }), 'Use 8 to 64 characters'));
await check('T03', 'Registration refuses someone under 16', async () => has(await visitor.post('/Account/Register', { ...registration, DateOfBirth: day(-3650) }), 'Age must be between 16 and 100'));
await check('T04', 'Nobody can register as an administrator', async () => has(await visitor.post('/Account/Register', { ...registration, Role: 'Administrator' }), 'created by another administrator'));
await check('T05', 'A client can register and sign in', async () => { const r = has(await visitor.post('/Account/Register', registration), 'Your account is ready'); if (r !== true) return r; return has(await newClient.login(newEmail, 'Str0ng!pass'), 'Test'); });
await check('T06', 'The same email cannot register twice', async () => has(await visitor.post('/Account/Register', registration), 'already exists'));
await check('T07', 'A wrong password is refused', async () => has(await visitor.login('sofia@healthtrack.demo', 'nope'), 'not correct'));
await check('T08', 'An account locks after five wrong passwords', async () => { for (let i = 0; i < 5; i++) await visitor.login(newEmail, 'wrong'); return has(await visitor.login(newEmail, 'Str0ng!pass'), 'Too many wrong attempts'); });
await check('T09', 'A new trainer has to wait for approval', async () => { const email = `trainer${run}@example.test`; await visitor.post('/Account/Register', { ...registration, Role: 'Trainer', Email: email, Specialisation: 'Mobility', ProfessionalType: 'PersonalTrainer' }); return has(await visitor.login(email, 'Str0ng!pass'), 'still has to approve'); });

// All demo users sign in to their own dashboard
await check('T10', 'Client dashboard opens with plans, chart and appointments', async () => { const p = await amaya.login('amaya@healthtrack.demo'); return [has(p, 'Today\'s workout'), has(p, 'data-chart="weight-data"'), has(p, 'Next appointments')].find(x => x !== true) ?? true; });
await check('T11', 'Trainer dashboard lists only their own clients', async () => { const p = await ruwan.login('ruwan@healthtrack.demo'); return [has(p, 'Dinesh Fernando'), lacks(p, 'Tharushi Jayasuriya')].find(x => x !== true) ?? true; });
await check('T12', 'Administrator dashboard shows system figures', async () => has(await admin.login('admin@healthtrack.demo'), 'System overview'));
await elena.login('elena@healthtrack.demo'); await dinesh.login('dinesh@healthtrack.demo');

const clientId = (await ruwan.get('/Trainer/Dashboard')).html.match(/\/Trainer\/Client\/(\d+)"><strong>Amaya/)[1];

// Access rules
await check('T13', 'A client cannot open the administrator pages', async () => (await amaya.get('/Admin/Users')).status === 403);
await check('T14', 'A trainer cannot open another trainer\'s client', async () => (await elena.get(`/Trainer/Client/${clientId}`)).status === 403);
await check('T15', 'A trainer cannot write a plan for another trainer\'s client', async () => (await elena.get(`/Plans/Workout?clientId=${clientId}`)).status === 403);
await check('T16', 'A form without an antiforgery token is refused', async () => (await amaya.request('/Notifications/MarkAllRead', { method: 'POST' })).status === 400);
await check('T17', 'Security headers are sent and private pages are not cached', async () => { const p = await amaya.get('/Client/Dashboard'); return p.headers.get('content-security-policy')?.includes("script-src 'self'") && p.headers.get('cache-control') === 'no-store'; });

// Logging
const activity = `Test ride ${run}`;
await check('T18', 'A workout is saved and its calories are estimated', async () => { const p = await amaya.post('/Logs/Workouts', { 'Form.Id': 0, 'Form.Activity': activity, 'Form.Date': day(0), 'Form.DurationMinutes': 30, 'Form.Category': 'Cycling', 'Form.Intensity': 'Moderate', 'Form.CaloriesBurned': '' }); return [has(p, 'Workout saved'), has(p, activity)].find(x => x !== true) ?? true; });
const logId = (await amaya.get('/Logs/Workouts')).html.match(new RegExp(`${activity}[\\s\\S]*?edit=(\\d+)`))?.[1];
await check('T19', 'A client cannot open or delete another client\'s workout', async () => { const open = (await dinesh.get(`/Logs/Workouts?edit=${logId}`)).status; await dinesh.post(`/Logs/DeleteWorkout/${logId}`, {}, '/Logs/Workouts'); return open === 404 && has(await amaya.get('/Logs/Workouts'), activity); });
await check('T20', 'A workout can be changed and deleted', async () => { const oldCalories = (await amaya.get(`/Logs/Workouts?edit=${logId}`)).html.match(/name="Form.CaloriesBurned"[^>]*value="(\d+)"/)?.[1]; if (!oldCalories) return 'calories not found in the form'; const p = await amaya.post('/Logs/Workouts', { 'Form.Id': logId, 'Form.Activity': activity + ' long', 'Form.Date': day(0), 'Form.DurationMinutes': 50, 'Form.Category': 'Cycling', 'Form.Intensity': 'Hard', 'Form.CaloriesBurned': oldCalories }); const changed = has(p, activity + ' long'); if (changed !== true) return changed; if (has(p, `Workout saved: ${oldCalories} calories`) === true) return 'the calories were not estimated again'; return lacks(await amaya.post(`/Logs/DeleteWorkout/${logId}`, {}, '/Logs/Workouts'), activity); });
await check('T21', 'A workout in the future is refused', async () => has(await amaya.post('/Logs/Workouts', { 'Form.Id': 0, 'Form.Activity': 'Future', 'Form.Date': day(1), 'Form.DurationMinutes': 30 }), 'in the future'));
await check('T22', 'A meal can be logged', async () => has(await newClient.post('/Logs/Meals', { 'Form.Id': 0, 'Form.Description': 'Test soup', 'Form.Date': day(0), 'Form.MealType': 'Lunch', 'Form.Calories': 320 }), 'Meal saved'));
await check('T23', 'Measurements give the right BMI (70 kg at 170 cm is 24.2)', async () => { const p = await newClient.post('/Logs/Measurements', { 'Form.Date': day(-1), 'Form.WeightKg': '70', 'Form.SystolicPressure': 120, 'Form.DiastolicPressure': 80 }); return [has(p, 'Measurements saved'), has(p, '24.2')].find(x => x !== true) ?? true; });
await check('T24', 'An impossible blood pressure is refused', async () => has(await newClient.post('/Logs/Measurements', { 'Form.Date': day(-1), 'Form.WeightKg': '70', 'Form.SystolicPressure': 80, 'Form.DiastolicPressure': 120 }), 'must be higher than the second'));
await check('T25', 'Script text in a log is shown as text, not run', async () => { const p = await newClient.post('/Logs/Meals', { 'Form.Id': 0, 'Form.Description': '<script>alert(1)</script>', 'Form.Date': day(0), 'Form.MealType': 'Snack', 'Form.Calories': 10 }); return [lacks(p, '<script>alert(1)'), has(p, '&lt;script&gt;')].find(x => x !== true) ?? true; });

// Administration
const newClientId = (await admin.get('/Admin/Assignments')).html.match(new RegExp(`name="clientId" value="(\\d+)"[^>]*>\\s*<select[^>]*Test Person ${run}`))?.[1];
const elenaId = (await admin.get('/Admin/Assignments')).html.match(/value="(\d+)">Elena Costa/)?.[1];
await check('T26', 'An administrator assigns a trainer to a client', async () => has(await admin.post('/Admin/Assign', { clientId: newClientId, trainerId: elenaId }, '/Admin/Assignments'), 'is now with Elena Costa'));

// Plans and feedback
const plan = [['Id', 0], ['ClientId', newClientId], ['Name', 'Test plan'], ['StartDate', day(0)], ['EndDate', day(28)], ['Exercises.Index', 'a'], ['Exercises[a].Day', 'Monday'], ['Exercises[a].Name', 'Squat'], ['Exercises[a].Category', 'Strength'], ['Exercises[a].Sets', 3], ['Exercises[a].Reps', 8], ['Exercises[a].DurationMinutes', 20], ['Exercises.Index', '7'], ['Exercises[7].Day', 'Friday'], ['Exercises[7].Name', 'Row'], ['Exercises[7].Category', 'Strength'], ['Exercises[7].DurationMinutes', 15]];
await check('T27', 'A trainer assigns a workout plan and the client sees it', async () => { const p = has(await elena.post('/Plans/Workout', plan, `/Plans/Workout?clientId=${newClientId}`), 'Workout plan assigned'); if (p !== true) return p; return has(await newClient.get('/Client/Plans'), 'Squat'); });
await check('T28', 'A plan without exercises is refused', async () => has(await elena.post('/Plans/Workout', plan.slice(0, 5), `/Plans/Workout?clientId=${newClientId}`), 'Add between 1 and 60 exercises'));
await check('T29', 'A trainer assigns a diet plan', async () => has(await elena.post('/Plans/Diet', [['Id', 0], ['ClientId', newClientId], ['Name', 'Test meals'], ['DailyCalorieTarget', 2000], ['StartDate', day(0)], ['EndDate', day(28)], ['Meals.Index', 0], ['Meals[0].MealType', 'Breakfast'], ['Meals[0].TimeOfDay', soon], ['Meals[0].Description', 'Oats'], ['Meals[0].Calories', 400]], `/Plans/Diet?clientId=${newClientId}`), 'Diet plan assigned'));
await check('T30', 'Feedback reaches the client with a notification', async () => { await elena.post('/Trainer/SendFeedback', { clientId: newClientId, message: `Well done ${run}` }, `/Trainer/Client/${newClientId}`); const d = has(await newClient.get('/Client/Dashboard'), `Well done ${run}`); if (d !== true) return d; return has(await newClient.get('/Notifications'), 'Feedback from your trainer'); });

await check('T31', 'A reminder arrives shortly before a planned meal', async () => { await newClient.get('/Client/Dashboard'); return has(await newClient.get('/Notifications'), `Breakfast at ${soon}`); });

// Appointments
const booking = (time, offset = 40) => ({ 'Form.ProfessionalId': elenaId, 'Form.Date': day(offset), 'Form.Time': time, 'Form.DurationMinutes': 30, 'Form.Mode': 'VideoCall', 'Form.Reason': `Reason ${run}` });
const offset = 8 + Math.floor(run / 1000) % 80;
await check('T32', 'A client asks for an appointment', async () => has(await newClient.post('/Appointments/Book', booking('10:00', offset), '/Appointments'), 'Request sent'));
await check('T33', 'An overlapping appointment is refused', async () => has(await amaya.post('/Appointments/Book', booking('10:15', offset), '/Appointments'), 'already taken'));
await check('T34', 'A time outside opening hours is refused', async () => has(await amaya.post('/Appointments/Book', booking('21:00', offset), '/Appointments'), 'between 07:00 and 20:00'));
const findAppointment = page => page.html.match(new RegExp(`Reason ${run}[\\s\\S]*?/Appointments/Cancel/(\\d+)`))?.[1];
const appointmentId = findAppointment(await elena.get('/Appointments'));
await check('T35', 'Another trainer cannot approve it', async () => has(await ruwan.post(`/Appointments/Approve/${appointmentId}`, {}, '/Appointments'), 'Appointment not found'));
await check('T36', 'The trainer approves it and the client is told', async () => { const p = has(await elena.post(`/Appointments/Approve/${appointmentId}`, {}, '/Appointments'), 'Appointment approved'); if (p !== true) return p; return has(await newClient.get('/Notifications'), 'Appointment approved'); });
await check('T37', 'The trainer moves it to another time', async () => has(await elena.post('/Appointments/Reschedule', { Id: appointmentId, Date: day(offset), Time: '14:00', DurationMinutes: 45, Note: 'Later is better' }, '/Appointments'), 'updated and approved'));
await check('T38', 'The client cancels it and the trainer is told', async () => { const p = has(await newClient.post(`/Appointments/Cancel/${appointmentId}`, {}, '/Appointments'), 'Appointment cancelled'); if (p !== true) return p; return has(await elena.get('/Notifications'), 'Appointment cancelled'); });

await check('T39', 'Two clients asking for the same slot at the same moment: only one gets it', async () => {
  const [a, b] = await Promise.all([amaya, dinesh].map(c => c.post('/Appointments/Book', booking('16:00', offset), '/Appointments')));
  const won = [a, b].filter(p => p.html.includes('Request sent')).length;
  const told = [a, b].filter(p => p.html.includes('already taken')).length;
  return (won === 1 && told === 1) || `${won} booked, ${told} refused, status ${a.status} and ${b.status}`;
});

// Reports, reminders, suspension, privacy
await check('T40', 'Reports show performance, popular routines and engagement', async () => { const p = await admin.get('/Reports?weeks=8'); const followed = page => page.html.split('Popular routines')[0].match(/\d+\s*%/g)?.join(' '); const four = followed(await admin.get('/Reports?weeks=4')); if (!four || four !== followed(p)) return `plan followed differs: ${four} and ${followed(p)}`; return [has(p, 'Popular routines'), has(p, 'Lower body strength'), has(p, 'Active clients each week')].find(x => x !== true) ?? true; });
await check('T41', 'A trainer\'s CSV holds only their own clients', async () => { const p = await ruwan.get('/Reports/Export'); return [has(p, 'Amaya Silva'), lacks(p, 'Tharushi')].find(x => x !== true) ?? true; });
await check('T42', 'An appointment reminder is made once, not on every visit', async () => { await amaya.get('/Client/Dashboard'); await amaya.get('/Client/Dashboard'); const n = (await amaya.get('/Notifications')).html.split('Appointment coming up').length - 1; return n === 1 || `found ${n}`; });
await check('T43', 'A suspended user is signed out straight away', async () => { await admin.post(`/Admin/SetStatus/${newClientId}`, { status: 'Suspended' }, '/Admin/Users'); const r = has(await newClient.get('/Client/Dashboard'), 'Keep me signed in'); await admin.post(`/Admin/SetStatus/${newClientId}`, { status: 'Active' }, '/Admin/Users'); return r; });
await check('T44', 'A client downloads their data', async () => { const p = await amaya.post('/Account/DownloadData', {}, '/Account/Profile'); return p.headers.get('content-type')?.includes('json') && Array.isArray(JSON.parse(p.html).Workouts); });
await check('T45', 'An unknown page shows a helpful message', async () => { const p = await amaya.get('/Home/DoesNotExist'); return p.status === 404 ? has(p, 'Page not found') : `status ${p.status}`; });
await check('T46', 'A client deletes their account with their password, and the account is gone', async () => {
  const leaver = new Browser(), email = `leaver${run}@example.test`, password = 'Str0ng!pass';
  await visitor.post('/Account/Register', { ...registration, Email: email });
  await leaver.login(email, password);
  await leaver.post('/Logs/Meals', { 'Form.Id': 0, 'Form.Description': 'Last meal', 'Form.Date': day(0), 'Form.MealType': 'Lunch', 'Form.Calories': 300 });
  return [
    has(await leaver.post('/Account/DeleteAccount', { password: 'wrong' }, '/Account/Profile'), 'nothing was deleted'),
    has(await leaver.post('/Account/DeleteAccount', { password }, '/Account/Profile'), 'health data were deleted'),
    has(await leaver.login(email, password), 'not correct')
  ].find(x => x !== true) ?? true;
});

for (const [id, name, ok, detail] of results) console.log(`${ok ? 'PASS' : 'FAIL'}  ${id}  ${name}${ok ? '' : `\n        ${detail}`}`);
const failed = results.filter(r => !r[2]).length;
console.log(`\n${results.length - failed} of ${results.length} passed`);
process.exit(failed ? 1 : 0);
