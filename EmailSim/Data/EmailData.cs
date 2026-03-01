public static class EmailData
{
    public static List<EmailModel> Templates =
    [
        // --- Category 1: Campus and Official (Usually safe) ---
        new EmailModel
        {
            Sender = "library@cityu.edu.hk",
            Subject = "Library Book Overdue Notice",
            Content = "The book \"Data Structures\" you borrowed is overdue. Please return it as soon as possible to avoid fines.",
            IsPhishing = false,
            Type = PhishingType.None
        },
        new EmailModel
        {
            Sender = "it-support@cityu.edu.hk",
            Subject = "Campus Password Expiration Reminder",
            Content = "Your campus password will expire in 3 days. Please go to the official portal to change it.",
            IsPhishing = false,
            Type = PhishingType.None
        },

        // --- Category 2: Banking and Finance (Common phishing targets) ---
        new EmailModel
        {
            Sender = "no-reply@hsbcl-secure-mail.com",
            Subject = "Your account has been temporarily locked",
            Content = "Abnormal activity detected. Please click here [http://hsbcl-verify-login.net] to verify your identity, otherwise your account will be frozen within 24 hours.",
            IsPhishing = true,
            Type = PhishingType.UrgentThreat
        },
        new EmailModel
        {
            Sender = "info@paypall-support.org",
            Subject = "Received a new payment",
            Content = "You have received a payment of $500 USD. Please click the link to confirm: http://paypall-receive.biz",
            IsPhishing = true,
            Type = PhishingType.FakeLink
        },

        // --- Category 3: Social Media and Entertainment ---
        new EmailModel
        {
            Sender = "security@faceboak-mail.com",
            Subject = "Someone tried to log into your account from Moscow",
            Content = "If this wasn't you, please click here immediately to change your password: http://secure-fb-accouut.com",
            IsPhishing = true,
            Type = PhishingType.UrgentThreat
        },
        new EmailModel
        {
            Sender = "no-reply@netflix.com",
            Subject = "Payment Method Update Notice",
            Content = "Your credit card information has expired. Please update your payment details to continue watching.",
            IsPhishing = false,
            Type = PhishingType.None
        },

        // --- Category 4: Lucky Draws and Fake Offers (Typical scams) ---
        new EmailModel
        {
            Sender = "rewards@epple-store.com",
            Subject = "Congratulations! You have won an iPhone 16 Pro",
            Content = "You have been selected as this month's lucky user. Just pay $10 for shipping to claim it: http://epple-free-gift.com",
            IsPhishing = true,
            Type = PhishingType.GiftScam
        },
        new EmailModel
        {
            Sender = "hr@amuzon-jobs.com",
            Subject = "High-Paying Work From Home Opportunity",
            Content = "Only 2 hours a day, $100 per hour. Please add LINE to contact and claim the position: http://amuzon-job-scam.net",
            IsPhishing = true,
            Type = PhishingType.GiftScam
        }
    ];
}