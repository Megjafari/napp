# How Napp works

Job hunting involves a lot of reading. Most ads turn out to be too senior, the wrong tech stack or in the wrong place, and you only find out halfway through.

Napp does that reading. It finds jobs, works out which ones fit and helps prepare the application. You still make the decisions and send everything yourself.

## From ad to application

1. **Search.** Every night at 01:00, Napp gets new ads from the Swedish Public Employment Service's open API. You choose which counties to search and whether to include remote jobs.
2. **Filter.** Simple rules throw out the obvious misses, like senior roles and ads asking for three or more years of experience. In one early run, 469 ads became 57.
3. **Match.** A local AI reads what's left and compares it with your profile. Each job gets a score.
4. **Choose.** Jobs that score 70% or more show up in Telegram, one at a time in a single message. Choose the ones you like and skip the rest.
5. **Prepare.** The AI drafts a cover letter and adjusts your CV for each one.
6. **Apply.** Read it, fix it, save it as a PDF and send it.

Napp doesn't fill in application forms. In a check of 32 good matches, 29 used an external form, spread across about 20 different sites. Automating those would break all the time, and some sites don't allow it.

## The AI model

Napp uses **Gemma 4 12B**, running in Ollama on an RTX 3060 at home. No paid AI service is needed, and profiles and CVs aren't sent to one.

The card has 12 GB of memory and is shared with a media server. The compressed version of Gemma takes up about 7 GB, so there's room for both.

Gemma and Qwen 3.5 9B were tested on the same ten ads:

| | Gemma 4 12B | Qwen 3.5 9B |
| --- | --- | --- |
| Time per ad, once loaded | about 10 s | about 7 s |
| Quotes that were really in the ad | 52 of 52 | 52 of 56 |
| Ads where it found no requirements | 0 | 3 |

Qwen was a bit faster, but Gemma was more reliable. For something that runs at night, that matters more. Ten ads is a small test, so this isn't a verdict on the models in general.

## Keeping the AI honest

The AI gets things wrong, so Napp doesn't just take its word for it.

**It doesn't set the score.** In the first test, both models gave every job 0 out of 100. Now the AI only finds the requirements, and normal code calculates the score.

**It has to show its work.** Each requirement needs an exact quote from the ad. If the quote isn't there, the requirement is thrown out. To say you meet a requirement, the AI has to point to a line in your profile.

**It can't rewrite your CV.** It can change the summary and the order of skills and projects. Jobs, dates and education stay untouched.

**You have the last word.** Cover letters are only drafts. One test letter claimed experience with Docker in production, which wasn't in the profile. That's why everything has to be read before it's sent.

## Where it runs

Napp runs on a homelab server with Coolify and Docker Compose. Ollama runs on a Kubernetes machine with the GPU. The app has no login yet, so it's only reachable from the home network or through Tailscale.

It's one backend, one frontend and one database. That's enough for an app with one user, and it's easy to change.

## Things that went wrong

**Too many jobs.** The first search returned every IT job in the area. The rule-based filter came from that.

**Exact profile quotes were too strict.** At first, the AI had to quote the profile word for word. It missed React even though it was right there. Numbering the lines and letting the AI pick a number worked much better.

**The AI made up line numbers.** Some were so large that the answer couldn't be read. Now it can only choose from lines that exist.

**The frontend wouldn't build on the server.** It worked locally, but a package was missing from the Alpine image. Switching the build to Debian fixed it.

## What's next

- A login
- Database backups
- Chatting with the AI in Telegram
- Better tests of how accurate the matching is
