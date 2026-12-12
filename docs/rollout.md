# First-paper pilot

Use the Windows Home release to verify one actual student session. The guardian confirms registered subjects, official exam dates and ChatGPT workspace eligibility before adding real study data.

## Start the local app

Open **ICSE Companion** from Start. In Setup, enter the registered subjects and language electives, then confirm the two physical notebooks. Use **Library** to add the verified exam timetable and relevant syllabus chapters.

## Test the Desktop client

1. Sign in to the new ChatGPT desktop app with the intended account. Use Work with local execution where the account and workspace support it. [OpenAI Desktop app](https://help.openai.com/en/articles/20001276-moving-to-the-new-chatgpt-desktop-app)
2. Prepare a repo-scoped plugin test workspace with `./packaging/Prepare-DesktopPilot.ps1`. Open the printed workspace folder in the supported Desktop client. Use the local marketplace entry to install **icse-companion** if the client exposes it. Keep Companion open during the check. [OpenAI local plugin packaging](https://developers.openai.com/plugins/build/plugins)
3. Begin with this prompt in the pilot workspace. “Use the ICSE Companion plugin to call `get_study_context` once. Tell me whether the registered subjects match Companion Setup.” The reply should show the same subjects, and the call should finish without a broker error.
4. With the student present, attach one non-mock practice paper. Identify the registered subject and edition, register the paper, then start its session. Confirm that **Now** shows the paper and **Progress** shows the indexed questions.
5. Work through one question and save the exact Notes copy text. Verify the chapter note and its source count in **Revision**. Mark handwriting only after it is written. Record the first answer separately with marks only when the rubric supports them.
6. Pause in Companion and resume from a fresh ChatGPT conversation. Read saved context before rewriting any progress. Save a guardian backup after the walkthrough.

If the Desktop client does not expose the local marketplace or cannot execute the plugin, record the exact error and the account/workspace type. A plugin directory submission for local MCP has a separate eligible-partner process. Use the ZIP for that route when the organization has access. [OpenAI desktop-only submissions](https://developers.openai.com/plugins/deploy/desktop-only)
