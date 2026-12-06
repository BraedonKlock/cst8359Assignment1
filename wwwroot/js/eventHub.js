const eventDetails = document.getElementById("event-details");
const notification = document.getElementById("organizer-notification");

if (eventDetails || notification) {
    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/eventHub")
        .withAutomaticReconnect()
        .build();

    const eventId = eventDetails
        ? Number(eventDetails.dataset.eventId)
        : null;

    function updateAttendees(count, attendees) {
        const attendeeCount =
            document.getElementById("attendee-count");

        const attendeeList =
            document.getElementById("attendee-list");

        const emptyMessage =
            document.getElementById("empty-attendees");

        if (!attendeeCount || !attendeeList) {
            return;
        }

        attendeeCount.textContent = count;
        attendeeList.replaceChildren();

        attendees.forEach(name => {
            const item = document.createElement("li");
            item.textContent = name;
            attendeeList.appendChild(item);
        });

        if (emptyMessage) {
            emptyMessage.hidden = count !== 0;
        }
    }

    connection.on(
        "AttendeesUpdated",
        (count, newAttendeeName, attendees) => {
            updateAttendees(count, attendees);

            const message =
                document.getElementById("attendee-update");

            if (message && newAttendeeName) {
                message.textContent =
                    `${newAttendeeName} joined the event.`;
            }
        });

    connection.on(
        "OrganizerNotification",
        message => {
            if (notification) {
                notification.textContent = message;
                notification.hidden = false;
            }
        });

    async function joinEvent() {
        if (eventId !== null) {
            const attendees = await connection.invoke(
                "JoinEvent", eventId);

            updateAttendees(attendees.length, attendees);
        }
    }

    async function startConnection() {
        try {
            await connection.start();
            await joinEvent();
        } catch (error) {
            console.error(error);

            if (connection.state ===
                signalR.HubConnectionState.Disconnected) {
                setTimeout(startConnection, 5000);
            }
        }
    }

    connection.onreconnected(async () => {
        try {
            await joinEvent();
        } catch (error) {
            console.error(error);
        }
    });

    connection.onclose(() => {
        setTimeout(startConnection, 5000);
    });

    startConnection();
}
