using InnerCV.Infrastructure.LinkedIn;
using Xunit;

namespace InnerCV.UnitTests;

public sealed class LinkedInParserTests
{
    [Fact]
    public async Task ParsePublicHtml_ExtractsRealExperienceEducationCertificationsAndPhoto()
    {
        const string html = """
            <html>
            <head>
              <script type="application/ld+json">
              {
                "@context": "http://schema.org",
                "@type": "Person",
                "name": "Ahsan Khan",
                "address": { "@type": "PostalAddress", "addressLocality": "London, United Kingdom" },
                "image": { "@type": "ImageObject", "contentUrl": "https://media.licdn.com/dms/image/v2/sample/profile-displayphoto-shrink_200_200/0/123" },
                "description": "Principal .NET & React Architect building healthcare platforms."
              }
              </script>
            </head>
            <body>
              <h1 class="top-card-layout__title">Ahsan Khan</h1>
              <h2 class="top-card-layout__headline">Principal Software Architect | .NET 10 &amp; React</h2>
              <section data-section="experience">
                <ul class="experience__list">
                  <li class="experience-item">
                    <h3><span class="experience-item__title">Principal Architect</span></h3>
                    <h4><span class="experience-item__subtitle">PulseCore Health</span></h4>
                    <p class="experience-item__meta-item">
                      <span class="date-range"><time>Jan 2022</time> - Present</span>
                    </p>
                    <p class="experience-item__meta-item">London, UK</p>
                    <div class="show-more-less-text__text--more">
                      - Architected multi-tenant .NET 10 &amp; React clinical system.<br/>
                      - Reduced response time by 45% across 120k monthly patients.
                    </div>
                  </li>
                </ul>
              </section>
              <section data-section="educationsDetails">
                <ul class="education__list">
                  <li class="education__list-item">
                    <h3><a>University of Manchester</a></h3>
                    <h4><span>BSc (Hons)</span><span>Computer Science</span></h4>
                    <span class="date-range"><time>2014</time> - <time>2018</time></span>
                  </li>
                </ul>
              </section>
              <section data-section="certifications">
                <ul>
                  <li class="profile-section-card">
                    <h3>Azure Solutions Architect Expert</h3>
                    <h4>Microsoft</h4>
                    <time>2024</time>
                  </li>
                </ul>
              </section>
            </body>
            </html>
            """;

        var parsed = await LinkedInPublicHtmlParser.ParseAsync(html);

        Assert.True(parsed.HasRealData);
        Assert.Equal("Ahsan Khan", parsed.FullName);
        Assert.Contains("Principal Software Architect", parsed.Headline);
        Assert.Equal("London, United Kingdom", parsed.Location);
        Assert.Contains("media.licdn.com", parsed.PhotoUrl);

        Assert.Single(parsed.ProfileData.Experiences);
        var exp = parsed.ProfileData.Experiences[0];
        Assert.Equal("Principal Architect", exp.Role);
        Assert.Equal("PulseCore Health", exp.Company);
        Assert.Equal("Jan 2022", exp.StartDate);
        Assert.True(exp.IsCurrent);
        Assert.Equal(2, exp.Highlights.Count);

        Assert.Single(parsed.ProfileData.Educations);
        var edu = parsed.ProfileData.Educations[0];
        Assert.Equal("University of Manchester", edu.Institution);
        Assert.Equal("BSc (Hons)", edu.Degree);
        Assert.Equal("Computer Science", edu.FieldOfStudy);
        Assert.Equal("2014", edu.StartYear);
        Assert.Equal("2018", edu.EndYear);

        Assert.Single(parsed.ProfileData.Certifications);
        Assert.Equal("Azure Solutions Architect Expert", parsed.ProfileData.Certifications[0].Name);
    }

    [Fact]
    public void ParsePastedLinkedInWebText_DeduplicatesAndExtractsExperienceUniversityAndSkills()
    {
        const string pasted = """
            Home
            My Network
            Jobs
            Ahsan Khan
            Ahsan Khan
            Senior Software Engineer | .NET & React
            London, United Kingdom
            About
            Building modern enterprise web applications in .NET 10, EF Core, and React.
            Experience
            Senior Software Engineer
            Senior Software Engineer
            Acme Digital · Full-time
            Jan 2021 - Present · 4 yrs
            London, United Kingdom · Hybrid
            - Delivered high-throughput ASP.NET Core APIs serving 80k users.
            - Mentored 5 engineers on TypeScript and Tailwind CSS.
            Education
            University of Leeds
            University of Leeds
            BSc Computer Science, Software Engineering
            2015 - 2019
            Skills
            C#, .NET 10, Entity Framework Core, React, TypeScript, Tailwind CSS
            Show all 12 skills
            """;

        var doc = LinkedInTextAndPdfParser.ParsePastedText(pasted, "https://www.linkedin.com/in/ahsan", "Fallback");

        Assert.Equal("Ahsan Khan", doc.FullName);
        Assert.Contains(".NET & React", doc.Headline);
        Assert.Single(doc.ProfileData.Experiences);
        Assert.Equal("Senior Software Engineer", doc.ProfileData.Experiences[0].Role);
        Assert.Equal("Acme Digital", doc.ProfileData.Experiences[0].Company);
        Assert.Equal(2, doc.ProfileData.Experiences[0].Highlights.Count);

        Assert.Single(doc.ProfileData.Educations);
        Assert.Equal("University of Leeds", doc.ProfileData.Educations[0].Institution);
        Assert.Equal("2015", doc.ProfileData.Educations[0].StartYear);
        Assert.Equal("2019", doc.ProfileData.Educations[0].EndYear);

        Assert.Contains("TypeScript", doc.ProfileData.Skills);
        Assert.Contains(".NET 10", doc.ProfileData.Skills);
    }
}
